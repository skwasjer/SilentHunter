using System.Diagnostics.CodeAnalysis;
using SilentHunter.Testing.IO;

namespace SilentHunter.FileFormats.IO;

public class StreamExtensionsTests
{
    [Fact]
    public async Task ReadExactlyAsync_should_read_all_bytes_when_stream_returns_partial_reads()
    {
        using var stream = new OneByteAtATimeStream([0x10, 0x20, 0x30]);
        byte[] buffer = new byte[3];

        await stream.ReadExactlyAsync(buffer, buffer.Length, TestContext.Current.CancellationToken);

        buffer.Should().Equal(0x10, 0x20, 0x30);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadExactlyAsync_should_throw_when_stream_ends_before_count()
    {
        using var stream = new MemoryStream([0x10]);
        Func<Task> action = async () => await stream.ReadExactlyAsync(new byte[2], 2);

        await action.Should().ThrowAsync<EndOfStreamException>();
    }

    [Fact]
    public async Task ReadExactlyAsync_should_not_read_when_count_is_zero()
    {
        using var stream = new MemoryStream([0x10]);

        await stream.ReadExactlyAsync([], 0, TestContext.Current.CancellationToken);

        stream.Position.Should().Be(0);
    }


    [Fact]
    public async Task ReadExactlyAsync_should_throw_when_cancelled_during_stream_read()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationAwareReadStream();
        Task readTask = stream.ReadExactlyAsync(new byte[1], 1, cancellationTokenSource.Token).AsTask();

        (await stream.ReadStarted).Should().Be(cancellationTokenSource.Token);
        cancellationTokenSource.Cancel();
        Func<Task> action = async () => await readTask;

        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task ReadExactlyAsync_should_throw_for_null_stream()
    {
        Func<Task> action = async () => await StreamExtensions.ReadExactlyAsync(null!, new byte[1], 1);

        await action.Should().ThrowAsync<ArgumentNullException>();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadExactlyAsync_should_throw_for_null_buffer()
    {
        using var stream = new MemoryStream();
        Func<Task> action = async () => await stream.ReadExactlyAsync(null!, 1);

        await action.Should().ThrowAsync<ArgumentNullException>();
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(2)]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadExactlyAsync_should_throw_when_count_is_out_of_range(int count)
    {
        using var stream = new MemoryStream();
        Func<Task> action = async () => await stream.ReadExactlyAsync(new byte[1], count);

        await action.Should().ThrowAsync<ArgumentOutOfRangeException>();
    }
}
