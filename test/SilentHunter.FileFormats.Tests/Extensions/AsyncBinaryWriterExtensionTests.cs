using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using SilentHunter.FileFormats.IO;
using SilentHunter.Testing.FluentAssertions;

namespace SilentHunter.FileFormats.Extensions;

public class AsyncBinaryWriterExtensionTests
{
    private enum SampleEnum
    {
        First = 100,
        Second
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct SampleStruct
    {
        public int First;
        public short Second;
    }

    [Fact]
    public async Task WriteAsync_should_match_binary_writer_string_extension_behavior()
    {
        using var expectedStream = new MemoryStream();
        using (var expectedWriter = new BinaryWriter(expectedStream, Encoding.UTF8, leaveOpen: true))
        {
            expectedWriter.WriteNullTerminatedString("null");
            expectedWriter.Write("fixed", 7, '.');
            expectedWriter.Write("raw", lengthPrefixed: false);
            expectedWriter.Write("terminated", '|');
            expectedWriter.Write("prefixed", lengthPrefixed: true);
        }

        // Act
        using var stream = new MemoryStream();
        using (var writer = new AsyncBinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            await writer.WriteNullTerminatedStringAsync("null", TestContext.Current.CancellationToken);
            await writer.WriteStringAsync("fixed", 7, '.', TestContext.Current.CancellationToken);
            await writer.WriteStringAsync("raw", lengthPrefixed: false, cancellationToken: TestContext.Current.CancellationToken);
            await writer.WriteStringAsync("terminated", '|', TestContext.Current.CancellationToken);
            await writer.WriteStringAsync("prefixed", lengthPrefixed: true, cancellationToken: TestContext.Current.CancellationToken);
        }

        // Assert
        stream.ToArray().Should().Equal(expectedStream.ToArray());
    }

    [Fact]
    public async Task WriteStructAsync_should_match_binary_writer_extension_output()
    {
        object[] values =
        [
            true,
            new byte[] { 0x10, 0x20 },
            new short[] { 0x1234, 0x5678 },
            System.Drawing.Color.FromArgb(0x33, 0x66, 0x99, 0xcc),
            SampleEnum.Second,
            new SampleStruct { First = 0x12345678, Second = -0x1234 }
        ];
        using var expectedStream = new MemoryStream();
        using (var expectedWriter = new BinaryWriter(expectedStream, Encoding.UTF8, leaveOpen: true))
        {
            expectedWriter.WriteStruct(values);
        }

        // Act
        using var stream = new MemoryStream();
        using (var writer = new AsyncBinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            await writer.WriteStructAsync(values, TestContext.Current.CancellationToken);
        }

        // Assert
        stream.ToArray().Should().Equal(expectedStream.ToArray());
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task WriteStructAsync_should_throw_when_cancelled_before_writing()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        using var stream = new MemoryStream();
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);

        // Act
        Func<Task> action = async () => await writer.WriteStructAsync(new byte[] { 0x10 }, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        stream.Length.Should().Be(0);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task WriteStructAsync_should_check_cancellation_between_array_items()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancelAfterFirstWriteStream(cancellationTokenSource);
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);

        // Act
        Func<Task> action = async () => await writer.WriteStructAsync(new short[] { 0x1234, 0x5678 }, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        stream.ToArray().Should().Equal(0x34, 0x12);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task WriteNullTerminatedStringAsync_should_throw_when_cancelled_before_writing()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        using var stream = new MemoryStream();
        using var writer = new AsyncBinaryWriter(stream, leaveOpen: true);

        // Act
        Func<Task> action = async () => await writer.WriteNullTerminatedStringAsync("value", cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
        stream.Length.Should().Be(0);
    }

    private sealed class CancelAfterFirstWriteStream(CancellationTokenSource cancellationTokenSource) : MemoryStream
    {
        private bool _hasWritten;

        public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            await base.WriteAsync(buffer, offset, count, cancellationToken);
            if (!_hasWritten)
            {
                _hasWritten = true;
                cancellationTokenSource.Cancel();
            }
        }
    }
}
