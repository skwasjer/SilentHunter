using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.DependencyInjection;
using SilentHunter.FileFormats.Dat.Chunks;
using SilentHunter.FileFormats.Fixtures;
using SilentHunter.Testing.Extensions;
using SilentHunter.Testing.FluentAssertions;
using SilentHunter.Testing.IO;

namespace SilentHunter.FileFormats.Dat;

[Collection(nameof(CompiledControllers))]
public class DatFileIntegrationTests : IDisposable
{
    private const string S3DSignature = "\0Modified with S3D - Silent 3ditor (version 0.9.9.0). © 2007-2009 skwas";

    private readonly CompiledControllersFixture _compiledControllers;
    private readonly IFileFactory _fileFactory;
    private readonly Stream _datFileStream;

    public DatFileIntegrationTests(CompiledControllersFixture compiledControllers)
    {
        _compiledControllers = compiledControllers ?? throw new ArgumentNullException(nameof(compiledControllers));
        _fileFactory = _compiledControllers.ServiceProvider.GetRequiredService<IFileFactory>();

        _datFileStream = new MemoryStream((GetType().Assembly.GetManifestResourceStream(GetType(), "DatFileTest.dat")
            ?? throw new InvalidOperationException("Embedded DAT test data was not found.")).ToArray());
        // S3D appends S3DSettings chunk of 12 bytes. Remove it.
        _datFileStream.SetLength(_datFileStream.Length - 12);
    }

    public void Dispose()
    {
        _datFileStream.Dispose();
    }

    [Fact]
    public async Task Given_loaded_datFile_when_checking_all_controllerData_should_not_contain_byte_arrays()
    {
        using DatFile datFile = _fileFactory.CreateFile<DatFile>();

        // Act
        await datFile.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);

        // Assert
        ControllerDataChunk[] controllerDataChunks = datFile.Chunks.OfType<ControllerDataChunk>().ToArray();
        controllerDataChunks.Should().NotBeEmpty();
        controllerDataChunks.Select(chunk => chunk.ControllerData)
            .Should()
            .NotContain(data => data is byte[], "all controllers should deserialize properly");
    }

    [Fact]
    public async Task Given_loaded_datFile_when_parsed_controllers_are_saved_and_reloaded_should_remain_deserializable()
    {
        using DatFile sourceDatFile = _fileFactory.CreateFile<DatFile>();
        using DatFile reloadedDatFile = _fileFactory.CreateFile<DatFile>();
        await sourceDatFile.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);

        object[] originalControllers = sourceDatFile.Chunks
            .OfType<ControllerDataChunk>()
            .Select(chunk => chunk.ControllerData)
            .ToArray();
        var originalControllerPayloads = new List<byte[]>();
        foreach (ControllerDataChunk controllerDataChunk in sourceDatFile.Chunks.OfType<ControllerDataChunk>())
        {
            using var directStream = new MemoryStream();
            await controllerDataChunk.SerializeAsync(directStream, false, TestContext.Current.CancellationToken);
            using var repeatedDirectStream = new MemoryStream();
            await controllerDataChunk.SerializeAsync(repeatedDirectStream, false, TestContext.Current.CancellationToken);
            repeatedDirectStream.ToArray().Should().Equal(directStream.ToArray(), $"serializing controller {controllerDataChunk.ControllerName} repeatedly should be stable");
            originalControllerPayloads.Add(directStream.ToArray());
        }

        using var stream = new MemoryStream();
        await sourceDatFile.SaveAsync(stream, TestContext.Current.CancellationToken);
        stream.Position = 0;

        // Act
        await reloadedDatFile.LoadAsync(stream, TestContext.Current.CancellationToken);
        ControllerDataChunk[] reloadedControllerChunks = reloadedDatFile.Chunks
            .OfType<ControllerDataChunk>()
            .ToArray();
        object[] reloadedControllers = reloadedControllerChunks.Select(chunk => chunk.ControllerData).ToArray();
        string[] fallbackControllers = reloadedControllerChunks
            .Where(chunk => chunk.ControllerData is byte[])
            .Select(chunk => $"{reloadedDatFile.Chunks.OfType<ControllerChunk>().LastOrDefault(controller => controller.Id == chunk.ParentId)?.Name ?? "<unknown>"} (subtype {chunk.SubType})")
            .ToArray();

        // Assert
        reloadedControllers.Should().NotBeEmpty();
        fallbackControllers.Should().BeEmpty();
        reloadedControllers.Select(data => data.GetType()).Should().Equal(originalControllers.Select(data => data.GetType()));
        reloadedControllerChunks.Should().HaveCount(originalControllerPayloads.Count);
        for (int index = 0; index < reloadedControllerChunks.Length; index++)
        {
            using var reloadedControllerStream = new MemoryStream();
            await reloadedControllerChunks[index].SerializeAsync(reloadedControllerStream, false, TestContext.Current.CancellationToken);
            reloadedControllerStream.ToArray().Should().Equal(originalControllerPayloads[index]);
        }
    }

    [Fact]
    public async Task Given_datFile_when_reloading_saved_file_should_be_equivalent()
    {
        using DatFile sourceDatFile = _fileFactory.CreateFile<DatFile>();
        using DatFile targetDatFile = _fileFactory.CreateFile<DatFile>();

        await sourceDatFile.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);
        DatChunk sourceModelChunk = sourceDatFile.Chunks[96];

        using (var ms = new MemoryStream())
        {
            await sourceDatFile.SaveAsync(ms, TestContext.Current.CancellationToken);
            ms.Position = 0;

            // Act
            await targetDatFile.LoadAsync(ms, TestContext.Current.CancellationToken);
        }

        ModelChunk sourceNormalsModel = sourceModelChunk.Should().BeOfType<ModelChunk>().Subject;
        ModelChunk reloadedNormalsModel = targetDatFile.Chunks[96].Should().BeOfType<ModelChunk>().Subject;
        sourceNormalsModel.Normals.Should().HaveCount(1_338);
        reloadedNormalsModel.Normals.Should().Equal(sourceNormalsModel.Normals);

        // Assert
        targetDatFile.Chunks.Should()
            .BeEquivalentTo(sourceDatFile.Chunks,
                options => options
                    .RespectingRuntimeTypes()
                    .IncludingProperties()
                    .IncludingFields()
                    .Excluding(c => c.ParentFile)
                    .Excluding(c => c.UnknownData)
            );
    }

    [Fact]
    public async Task Given_loaded_datFile_when_saving_should_preserve_exact_bytes()
    {
        using DatFile sourceDatFile = _fileFactory.CreateFile<DatFile>();

        await sourceDatFile.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);

        using var ms = new MemoryStream();
        // Act
        // In order to make binary comparison, inject S3D signature. Our test file was made with S3D, thus we need this in there.
        sourceDatFile.Chunks
            .OfType<AuthorInfoChunk>()
            .First()
            .Description += S3DSignature;
        await sourceDatFile.SaveAsync(ms, TestContext.Current.CancellationToken);

        // Assert
        _datFileStream.Position = 0;
        byte[] sourceBytes = _datFileStream.ToArray();
        byte[] savedBytes = ms.ToArray();

        savedBytes.Should().Equal(sourceBytes);
    }

    [Fact]
    public async Task Given_loaded_datFile_when_serializing_each_chunk_should_preserve_exact_bytes()
    {
        using DatFile sourceDatFile = _fileFactory.CreateFile<DatFile>();
        await sourceDatFile.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);
        byte[] sourceBytes = _datFileStream.ToArray();
        var binaryMismatches = new List<string>();

        // Act / Assert
        foreach (DatChunk chunk in sourceDatFile.Chunks)
        {
            long originalOffset = chunk.FileOffset;
            long originalSize = chunk.Size;
            if (chunk is AuthorInfoChunk authorInfoChunk)
            {
                authorInfoChunk.Description += S3DSignature;
            }

            using var serializedChunk = new MemoryStream();
            await chunk.SerializeAsync(serializedChunk, includeHeader: true, TestContext.Current.CancellationToken);

            byte[] expectedBytes = sourceBytes
                .Skip((int)originalOffset + sizeof(int))
                .Take((int)originalSize - sizeof(int))
                .ToArray();
            byte[] actualBytes = serializedChunk.ToArray();
            if (!actualBytes.SequenceEqual(expectedBytes))
            {
                binaryMismatches.Add($"{chunk.GetType().Name} at offset {originalOffset}: expected {expectedBytes.Length} bytes, got {actualBytes.Length}");
            }
        }

        binaryMismatches.Should().BeEmpty("each loaded chunk should serialize to its original bytes");
    }

    [Fact]
    public async Task DatChunk_clone_should_roundtrip_chunk_data()
    {
        using DatFile datFile = _fileFactory.CreateFile<DatFile>();
        await datFile.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);

        AuthorInfoChunk original = datFile.Chunks.OfType<AuthorInfoChunk>().Single();

        // Act
        var clone = (AuthorInfoChunk)original.Clone();

        // Assert
        clone.Author.Should().Be(original.Author);
        clone.Description.Should().Be(original.Description);
    }

    [Fact]
    public async Task LoadAsync_and_SaveAsync_should_leave_caller_streams_open()
    {
        using DatFile datFile = _fileFactory.CreateFile<DatFile>();
        using var source = new MemoryStream(_datFileStream.ToArray());

        // Act
        await datFile.LoadAsync(source, TestContext.Current.CancellationToken);

        // Assert
        source.CanRead.Should().BeTrue();

        using var target = new MemoryStream();

        // Act
        await datFile.SaveAsync(target, TestContext.Current.CancellationToken);

        // Assert
        target.CanWrite.Should().BeTrue();
        target.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task LoadAsync_should_clear_items_before_loading()
    {
        using DatFile sut = _fileFactory.CreateFile<DatFile>();

        var authorInfoChunk = new AuthorInfoChunk { Author = "test" };
        sut.Chunks.Add(authorInfoChunk);

        // Act
        await sut.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);

        // Assert
        AuthorInfoChunk actualAuthorInfoChunk = sut.Chunks.Should()
            .HaveCountGreaterThan(1)
            .And.Subject.OfType<AuthorInfoChunk>()
            .Should()
            .ContainSingle()
            .Which;
        actualAuthorInfoChunk.Should().NotBeSameAs(authorInfoChunk);
        actualAuthorInfoChunk.Author.Should().NotBe("test");
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task LoadAsync_should_cancel_during_async_read_without_wrapping_cancellation()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAfterFirstIoStream(_datFileStream.ToArray(), cancellationTokenSource);
        using DatFile sut = _fileFactory.CreateFile<DatFile>();

        // Act
        Func<Task> action = () => sut.LoadAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task LoadAsync_should_cancel_when_end_of_stream_is_observed()
    {
        using DatFile source = _fileFactory.CreateFile<DatFile>();
        using var serialized = new MemoryStream();
        await source.SaveAsync(serialized, TestContext.Current.CancellationToken);

        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAtStreamEndStream(serialized.ToArray(), cancellationTokenSource, cancelOnEndCheck: true, cancelOnReadEnd: false);
        using DatFile sut = _fileFactory.CreateFile<DatFile>();

        // Act
        Func<Task> action = () => sut.LoadAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task LoadAsync_should_replace_state_when_loading_another_file_after_cancellation()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        byte[] interruptedFile = _datFileStream.ToArray();
        BitConverter.GetBytes(uint.MaxValue).CopyTo(interruptedFile, sizeof(uint));
        using var interruptedStream = new CancellationAfterFirstIoStream(interruptedFile, cancellationTokenSource);
        using DatFile sut = _fileFactory.CreateFile<DatFile>();

        // Act
        Func<Task> cancelledLoad = () => sut.LoadAsync(interruptedStream, cancellationTokenSource.Token);

        // Assert
        await cancelledLoad.Should().ThrowAsync<OperationCanceledException>();
        sut.HeaderFlags.Should().Be(uint.MaxValue);
        sut.Chunks.Should().BeEmpty();

        using DatFile expected = _fileFactory.CreateFile<DatFile>();
        _datFileStream.Position = 0;
        // Act
        await expected.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);
        _datFileStream.Position = 0;

        // Assert
        expected.HeaderFlags.Should().NotBe(uint.MaxValue);

        // Act
        await sut.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);

        // Assert
        sut.HeaderFlags.Should().Be(expected.HeaderFlags);
        sut.Chunks.Should().BeEquivalentTo(expected.Chunks,
            options => options
                .RespectingRuntimeTypes()
                .IncludingProperties()
                .IncludingFields()
                .Excluding(c => c.ParentFile)
                .Excluding(c => c.UnknownData));
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task SaveAsync_should_write_synchronously_with_factory_buffering_disabled()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAfterFirstIoStream(cancellationTokenSource);
        using DatFile sut = _fileFactory.CreateFile<DatFile>();

        // Act
        Func<Task> action = () => sut.SaveAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().NotThrowAsync();
        cancellationTokenSource.IsCancellationRequested.Should().BeFalse();
        stream.Length.Should().Be(12);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task SaveAsync_should_cancel_when_the_last_write_completes()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAfterFirstIoStream(cancellationTokenSource, cancelOnSynchronousIo: true);
        using DatFile sut = _fileFactory.CreateFile<DatFile>();

        // Act
        Func<Task> action = () => sut.SaveAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }
}
