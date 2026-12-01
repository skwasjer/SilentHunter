using System.Diagnostics.CodeAnalysis;
using System.Text;
using SilentHunter.Testing.FluentAssertions;
using SilentHunter.Testing.IO;

namespace SilentHunter.FileFormats.IO;

public sealed class AsyncBinaryWriterTests
{
    [Fact]
    public async Task WritePrimitiveAsync_should_write_little_endian_values()
    {
        using var stream = new MemoryStream();
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);

        // Act
        await writer.WriteSByteAsync(-2, TestContext.Current.CancellationToken);
        await writer.WriteByteAsync(0xAB, TestContext.Current.CancellationToken);
        await writer.WriteInt16Async(0x1234, TestContext.Current.CancellationToken);
        await writer.WriteUInt16Async(0xABCD, TestContext.Current.CancellationToken);
        await writer.WriteInt32Async(0x12345678, TestContext.Current.CancellationToken);
        await writer.WriteUInt32Async(0x89ABCDEF, TestContext.Current.CancellationToken);
        await writer.WriteInt64Async(0x0123456789ABCDEF, TestContext.Current.CancellationToken);
        await writer.WriteUInt64Async(0xFEDCBA9876543210, TestContext.Current.CancellationToken);
        await writer.WriteSingleAsync(1.5f, TestContext.Current.CancellationToken);
        await writer.WriteDoubleAsync(-2.5d, TestContext.Current.CancellationToken);
        await writer.WriteBooleanAsync(true, TestContext.Current.CancellationToken);

        // Assert
        stream.ToArray()
            .Should()
            .Equal(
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
                0x01);
    }

    [Fact]
    public async Task WriteBytesAsync_should_write_requested_slice()
    {
        using var stream = new MemoryStream();
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);

        // Act
        await writer.WriteBytesAsync([0x10, 0x20, 0x30, 0x40], 1, 2, TestContext.Current.CancellationToken);

        // Assert
        stream.ToArray().Should().Equal(0x20, 0x30);
    }

    [Fact]
    public async Task WriteBytesAsync_should_write_all_bytes_when_stream_processes_small_segments()
    {
        using var stream = new SegmentedWriteStream();
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);

        // Act
        await writer.WriteBytesAsync([0x10, 0x20, 0x30, 0x40], TestContext.Current.CancellationToken);

        // Assert
        stream.ToArray().Should().Equal(0x10, 0x20, 0x30, 0x40);
    }

    [Fact]
    public async Task WriteBytesAsync_should_pass_token_to_stream_and_cancel_in_flight_write()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAwareWriteStream();
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);
        Task writeTask = writer.WriteBytesAsync([0x10], cancellationTokenSource.Token).AsTask();

        // Act
        (await stream.WriteStarted).Should().Be(cancellationTokenSource.Token);
        cancellationTokenSource.Cancel();
        Func<Task> action = async () => await writeTask;

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task WriteInt32Async_should_throw_when_cancelled_before_writing()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        using var stream = new MemoryStream();
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);


        // Act
        Func<Task> action = async () => await writer.WriteInt32Async(0x12345678, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        stream.Length.Should().Be(0);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task WriteStringAsync_should_throw_when_cancelled_before_writing()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        using var stream = new MemoryStream();
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);

        // Act
        Func<Task> action = async () => await writer.WriteStringAsync("value", cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        stream.Length.Should().Be(0);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task WriteCharAsync_should_throw_when_cancelled_before_writing()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        using var stream = new MemoryStream();
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);

        // Act
        Func<Task> action = async () => await writer.WriteCharAsync('x', cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        stream.Length.Should().Be(0);
    }

    [Fact]
    public async Task WriteStringAsync_should_use_the_configured_encoding_and_binary_writer_format()
    {
        using var stream = new MemoryStream();
        using var writer = new AsyncBinaryWriter(stream, Encoding.UTF8, leaveOpen: true);

        // Act
        await writer.WriteStringAsync("åB", TestContext.Current.CancellationToken);
        await writer.WriteCharAsync('Ç', TestContext.Current.CancellationToken);
        await writer.WriteCharsAsync(['D', 'E'], TestContext.Current.CancellationToken);

        // Assert
        using var expectedStream = new MemoryStream();
        using (var expectedWriter = new BinaryWriter(expectedStream, Encoding.UTF8, leaveOpen: true))
        {
            expectedWriter.Write("åB");
            expectedWriter.Write('Ç');
            expectedWriter.Write(['D', 'E']);
        }

        stream.ToArray().Should().Equal(expectedStream.ToArray());
    }

    [Fact]
    public async Task WritePrimitiveAsync_should_round_trip_through_async_reader()
    {
        using var stream = new MemoryStream();

        // Act
        using (var writer = new AsyncBinaryWriter(stream, leaveOpen: true))
        {
            await writer.WriteInt16Async(-1234, TestContext.Current.CancellationToken);
            await writer.WriteUInt32Async(0x12345678, TestContext.Current.CancellationToken);
            await writer.WriteSingleAsync(1.25f, TestContext.Current.CancellationToken);
            await writer.WriteBooleanAsync(false, TestContext.Current.CancellationToken);
        }

        // Assert
        stream.Position = 0;
        using var reader = new AsyncBinaryReader(stream);

        (await reader.ReadInt16Async(TestContext.Current.CancellationToken)).Should().Be(-1234);
        (await reader.ReadUInt32Async(TestContext.Current.CancellationToken)).Should().Be(0x12345678);
        (await reader.ReadSingleAsync(TestContext.Current.CancellationToken)).Should().Be(1.25f);
        (await reader.ReadBooleanAsync(TestContext.Current.CancellationToken)).Should().BeFalse();
    }

    [Fact]
    public async Task Dispose_should_leave_stream_open_by_default()
    {
        using var stream = new MemoryStream();

        // Act
        using (var writer = new AsyncBinaryWriter(stream))
        {
            await writer.WriteByteAsync(0x10, TestContext.Current.CancellationToken);
        }

        // Assert
        stream.CanWrite.Should().BeTrue();
    }

    private sealed class SegmentedWriteStream : MemoryStream
    {
        public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            while (count > 0)
            {
                await base.WriteAsync(buffer, offset, 1, cancellationToken);
                offset++;
                count--;
            }
        }
    }
}
