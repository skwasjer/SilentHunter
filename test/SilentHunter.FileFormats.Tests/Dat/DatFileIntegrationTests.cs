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
        datFile.Chunks
            .Should()
            .NotBeEmpty()
            .And.Subject.OfType<ControllerDataChunk>()
            .Select(cd => cd.ControllerData)
            .Should()
            .NotBeEmpty()
            .And
            .NotBeOfType<byte[]>("all controllers should deserialize properly");
    }

    [Fact]
    public async Task Given_datFile_when_reloading_saved_file_should_be_equivalent()
    {
        using DatFile sourceDatFile = _fileFactory.CreateFile<DatFile>();
        using DatFile targetDatFile = _fileFactory.CreateFile<DatFile>();

        await sourceDatFile.LoadAsync(_datFileStream, TestContext.Current.CancellationToken);

        using (var ms = new MemoryStream())
        {
            await sourceDatFile.SaveAsync(ms, TestContext.Current.CancellationToken);
            ms.Position = 0;

            // Act
            await targetDatFile.LoadAsync(ms, TestContext.Current.CancellationToken);
        }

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
    public async Task Given_loaded_datFile_when_saving_should_be_binary_equivalent()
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

        savedBytes.Should().BeEquivalentTo(sourceBytes);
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
    public async Task SaveAsync_should_cancel_during_async_write_without_wrapping_cancellation()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAfterFirstIoStream(cancellationTokenSource);
        using DatFile sut = _fileFactory.CreateFile<DatFile>();

        // Act
        Func<Task> action = () => sut.SaveAsync(stream, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }
}
