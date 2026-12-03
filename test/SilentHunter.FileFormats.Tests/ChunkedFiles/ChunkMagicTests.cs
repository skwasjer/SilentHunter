using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using SilentHunter.Testing.IO;

namespace SilentHunter.FileFormats.ChunkedFiles;

public sealed class ChunkMagicTests
{
    [Fact]
    public void Bytes_should_keep_a_private_setter()
    {
        MethodInfo? setter = typeof(Chunk<>).GetProperty(nameof(Chunk<>.Bytes))?.GetSetMethod(nonPublic: true);

        setter.Should().NotBeNull();
        setter.IsPrivate.Should().BeTrue();
    }

    [Fact]
    public async Task ReadMagicAsync_should_read_little_endian_magic()
    {
        using var stream = new MemoryStream([0x34, 0x12]);
        using var reader = new ChunkReader<short, IChunk>(stream, Substitute.For<IChunkResolver>(), Substitute.For<IChunkActivator>(), leaveOpen: true);

        // Act
        short magic = await reader.ReadMagicAsync(TestContext.Current.CancellationToken);

        // Assert
        magic.Should().Be(0x1234);
        stream.Position.Should().Be(2);
    }

    [Fact]
    public async Task WriteMagicAsync_should_write_little_endian_magic()
    {
        using var stream = new MemoryStream();
        using var writer = new ChunkWriter<short, IChunk>(stream, leaveOpen: true);

        // Act
        await writer.WriteMagicAsync(0x1234, TestContext.Current.CancellationToken);

        // Assert
        stream.ToArray().Should().Equal(0x34, 0x12);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadMagicAsync_should_honor_pre_cancelled_tokens()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        using var readStream = new MemoryStream([0x34, 0x12]);
        using var reader = new ChunkReader<short, IChunk>(readStream, Substitute.For<IChunkResolver>(), Substitute.For<IChunkActivator>(), leaveOpen: true);

        // Act
        Func<Task> readMagic = () => reader.ReadMagicAsync(cancellationTokenSource.Token);

        // Assert
        await readMagic.Should().ThrowAsync<OperationCanceledException>();
        readStream.Position.Should().Be(0);
    }


    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task WriteMagicAsync_should_honor_pre_cancelled_tokens()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        using var writeStream = new MemoryStream();
        using var writer = new ChunkWriter<short, IChunk>(writeStream, leaveOpen: true);

        // Act
        Func<Task> writeMagic = () => writer.WriteMagicAsync(0x1234, cancellationTokenSource.Token);

        // Assert
        await writeMagic.Should().ThrowAsync<OperationCanceledException>();
        writeStream.Length.Should().Be(0);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChunkReader_dispose_should_respect_leaveOpen(bool leaveOpen)
    {
        using var stream = new MemoryStream([0x34, 0x12]);
        var reader = new ChunkReader<short, IChunk>(stream, Substitute.For<IChunkResolver>(), Substitute.For<IChunkActivator>(), leaveOpen);

        // Act
        reader.Dispose();

        // Assert
        stream.CanRead.Should().Be(leaveOpen);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void ChunkWriter_dispose_should_respect_leaveOpen(bool leaveOpen)
    {
        using var stream = new MemoryStream();
        var writer = new ChunkWriter<short, IChunk>(stream, leaveOpen);

        // Act
        writer.Dispose();

        // Assert
        stream.CanWrite.Should().Be(leaveOpen);
    }

    [Fact]
    public async Task ChunkWriter_dispose_should_flush_target_synchronously()
    {
        using var stream = new FlushCountingStream();
        var writer = new ChunkWriter<short, IChunk>(stream, leaveOpen: true);
        await writer.WriteMagicAsync(0x1234, TestContext.Current.CancellationToken);

        // Act
        writer.Dispose();

        // Assert
        stream.SynchronousFlushCallCount.Should().BeGreaterThan(0);
        stream.AsynchronousFlushCallCount.Should().Be(0);
    }
}
