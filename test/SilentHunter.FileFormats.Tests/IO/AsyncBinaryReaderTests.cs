using System.Diagnostics.CodeAnalysis;
using System.Text;
using SilentHunter.Testing.IO;

namespace SilentHunter.FileFormats.IO;

public sealed class AsyncBinaryReaderTests : IDisposable
{
    private readonly AsyncBinaryReader _sut;
    private readonly BinaryWriter _writer;

    public AsyncBinaryReaderTests()
    {
        var ms = new MemoryStream();
        _sut = new AsyncBinaryReader(ms, Encoding.UTF8, leaveOpen: false);
        _writer = new BinaryWriter(ms, Encoding.UTF8, leaveOpen: true);
    }

    public void Dispose()
    {
        _sut.Dispose();
        _writer.Dispose();
    }

    [Fact]
    public async Task ReadSingleAsync_should_return_expected()
    {
        const float value = 1.234f;
        _writer.Write(value);
        _writer.BaseStream.Position = 0;

        float result = await _sut.ReadSingleAsync(TestContext.Current.CancellationToken);
        result.Should().Be(value);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadSingleAsync_should_throw_when_cancelling()
    {
        using var cts = new CancellationTokenSource();
        const float value = 1.234f;
        _writer.Write(value);
        _writer.BaseStream.Position = 0;

        // Act
        cts.Cancel();
        Func<Task> act = async () => await _sut.ReadSingleAsync(cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task ReadDoubleAsync_should_return_expected()
    {
        const double value = 1.234D;
        _writer.Write(value);
        _writer.BaseStream.Position = 0;

        double result = await _sut.ReadDoubleAsync(TestContext.Current.CancellationToken);
        result.Should().Be(value);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadDoubleAsync_should_throw_when_cancelling()
    {
        using var cts = new CancellationTokenSource();
        const double value = 1.234D;
        _writer.Write(value);
        _writer.BaseStream.Position = 0;

        // Act
        cts.Cancel();
        Func<Task> act = async () => await _sut.ReadDoubleAsync(cts.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task ReadPrimitiveAsync_should_read_little_endian_values()
    {
        byte[] data =
        [
            0xFE,
            0xAB,
            0x34, 0x12,
            0xCD, 0xAB,
            0x78, 0x56, 0x34, 0x12,
            0xEF, 0xCD, 0xAB, 0x89,
            0xEF, 0xCD, 0xAB, 0x89, 0x67, 0x45, 0x23, 0x01,
            0x10, 0x32, 0x54, 0x76, 0x98, 0xBA, 0xDC, 0xFE,
            0x00, 0x00, 0xC0, 0x3F,
            0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x04, 0xC0,
            0x80
        ];
        using var stream = new MemoryStream(data);
        using var reader = new AsyncBinaryReader(stream);

        (await reader.ReadSByteAsync(TestContext.Current.CancellationToken)).Should().Be(-2);
        (await reader.ReadByteAsync(TestContext.Current.CancellationToken)).Should().Be(0xAB);
        (await reader.ReadInt16Async(TestContext.Current.CancellationToken)).Should().Be(0x1234);
        (await reader.ReadUInt16Async(TestContext.Current.CancellationToken)).Should().Be(0xABCD);
        (await reader.ReadInt32Async(TestContext.Current.CancellationToken)).Should().Be(0x12345678);
        (await reader.ReadUInt32Async(TestContext.Current.CancellationToken)).Should().Be(0x89ABCDEF);
        (await reader.ReadInt64Async(TestContext.Current.CancellationToken)).Should().Be(0x0123456789ABCDEF);
        (await reader.ReadUInt64Async(TestContext.Current.CancellationToken)).Should().Be(0xFEDCBA9876543210);
        (await reader.ReadSingleAsync(TestContext.Current.CancellationToken)).Should().Be(1.5f);
        (await reader.ReadDoubleAsync(TestContext.Current.CancellationToken)).Should().Be(-2.5d);
        (await reader.ReadBooleanAsync(TestContext.Current.CancellationToken)).Should().BeTrue();
        stream.Position.Should().Be(stream.Length);
    }

    [Fact]
    public async Task ReadInt32Async_should_read_when_stream_returns_partial_reads()
    {
        using var stream = new OneByteAtATimeStream([0x78, 0x56, 0x34, 0x12]);
        using var reader = new AsyncBinaryReader(stream);

        (await reader.ReadInt32Async(TestContext.Current.CancellationToken)).Should().Be(0x12345678);
    }

    [Fact]
    public async Task ReadBytesAsync_should_read_requested_bytes_when_stream_returns_partial_reads()
    {
        using var stream = new OneByteAtATimeStream([0x10, 0x20, 0x30, 0x40]);
        using var reader = new AsyncBinaryReader(stream);

        (await reader.ReadBytesAsync(4, TestContext.Current.CancellationToken)).Should().Equal(0x10, 0x20, 0x30, 0x40);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadBytesAsync_should_throw_when_requested_bytes_exceed_stream()
    {
        using var stream = new MemoryStream([0x10, 0x20]);
        using var reader = new AsyncBinaryReader(stream);
        Func<Task> action = async () => await reader.ReadBytesAsync(3, TestContext.Current.CancellationToken);

        await action.Should().ThrowAsync<EndOfStreamException>();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadBytesAsync_should_throw_when_cancelled_before_reading()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        using var stream = new MemoryStream([0x10]);
        using var reader = new AsyncBinaryReader(stream);
        Func<Task> action = async () => await reader.ReadBytesAsync(1, cancellationTokenSource.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
        stream.Position.Should().Be(0);
    }

    [Fact]
    public async Task ReadCharsAsync_should_use_the_configured_encoding()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes("åB"));
        using var reader = new AsyncBinaryReader(stream, Encoding.UTF8);

        (await reader.ReadCharAsync(TestContext.Current.CancellationToken)).Should().Be('å');
        (await reader.ReadCharsAsync(1, TestContext.Current.CancellationToken)).Should().Equal('B');
    }

    [Fact]
    public async Task ReadStringAsync_should_read_a_binary_writer_string()
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write("Reader string");
        }

        stream.Position = 0;
        using var reader = new AsyncBinaryReader(stream, Encoding.UTF8);

        (await reader.ReadStringAsync(TestContext.Current.CancellationToken)).Should().Be("Reader string");
    }
}
