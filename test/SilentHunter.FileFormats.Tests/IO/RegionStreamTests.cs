namespace SilentHunter.FileFormats.IO;

public class RegionStreamTests
{
    private static Stream GetTestStream(long seekToPosition = 0)
    {
        var ms = new MemoryStream(File.ReadAllBytes(typeof(RegionStreamTests).Assembly.Location)) { Position = seekToPosition };
        return ms;
    }

    [Fact]
    public void stream_starts_at_start()
    {
        const long length = 200L;

        using var s = new RegionStream(GetTestStream(), length);
        s.Position.Should().Be(0, "because a region stream starts at 0");
        s.BaseStream.Position.Should().Be(0, "because the base stream started at 0");
        s.Length.Should().Be(length, "because a region stream has a fixed length of {0}", length);
    }

    [Fact]
    public void stream_starts_in_middle()
    {
        const long position = 100L;
        const long length = 200L;

        using var s = new RegionStream(GetTestStream(position), length);
        s.Position.Should().Be(0, "because a region stream starts at 0");
        s.BaseStream.Position.Should().Be(position, "because a region stream starts at {0}", position);
        s.Length.Should().Be(length, "because a region stream has a fixed length of {0}", length);
    }

    [Fact]
    public void stream_can_seek_from_begin()
    {
        Stream testStream = GetTestStream();
        long origin = testStream.Position = testStream.Length / 2;

        Action action;

        const long length = 500L;
        using var s = new RegionStream(testStream, length);
        s.Position.Should().Be(0, "because a region stream starts at 0");

        action = () => s.Seek(-10, SeekOrigin.Begin);
        action.Should().Throw<IOException>("because offset is less then 0");
        s.Position.Should().Be(0, "because position should not have changed");
        s.BaseStream.Position.Should().Be(origin);

        s.Seek(50, SeekOrigin.Begin);
        s.Position.Should().Be(50);
        s.BaseStream.Position.Should().Be(origin + 50);

        s.Seek(100, SeekOrigin.Begin);
        s.Position.Should().Be(100);
        s.BaseStream.Position.Should().Be(origin + 100);

        action = () => s.Seek(length + 50, SeekOrigin.Begin);
        action.Should().Throw<IOException>("because offset exceeds end of stream");
        s.Position.Should().Be(100, "because position should not have changed");
        s.BaseStream.Position.Should().Be(origin + 100);
    }

    [Fact]
    public void stream_can_seek_from_current()
    {
        Stream testStream = GetTestStream();
        long origin = testStream.Position = testStream.Length / 2;

        Action action;

        const long length = 500L;
        using var s = new RegionStream(testStream, length);
        s.Position.Should().Be(0, "because a region stream starts at 0");

        action = () => s.Seek(-10, SeekOrigin.Current);
        action.Should().Throw<IOException>("because new position is less then 0");
        s.Position.Should().Be(0, "because position should not have changed");
        s.BaseStream.Position.Should().Be(origin);

        s.Seek(50, SeekOrigin.Current);
        s.Position.Should().Be(50);
        s.BaseStream.Position.Should().Be(origin + 50);

        s.Seek(70, SeekOrigin.Current);
        s.Position.Should().Be(120);
        s.BaseStream.Position.Should().Be(origin + 120);

        s.Seek(-20, SeekOrigin.Current);
        s.Position.Should().Be(100);
        s.BaseStream.Position.Should().Be(origin + 100);

        action = () => s.Seek(length + 50, SeekOrigin.Current);
        action.Should().Throw<IOException>("because new position exceeds end of stream");
        s.Position.Should().Be(100, "because position should not have changed");
        s.BaseStream.Position.Should().Be(origin + 100);
    }

    [Fact]
    public void stream_can_seek_from_end()
    {
        Stream testStream = GetTestStream();
        long origin = testStream.Position = testStream.Length / 2;

        Action action;

        const long length = 500L;
        using var s = new RegionStream(testStream, length);
        s.Position.Should().Be(0, "because a region stream starts at 0");

        action = () => s.Seek(-10, SeekOrigin.End);
        action.Should().Throw<IOException>("because offset is less then 0");
        s.Position.Should().Be(0, "because position should not have changed");
        s.BaseStream.Position.Should().Be(origin);

        s.Seek(50, SeekOrigin.End);
        s.Position.Should().Be(length - 50);
        s.BaseStream.Position.Should().Be(origin + length - 50);

        action = () => s.Seek(length + 50, SeekOrigin.End);
        action.Should().Throw<IOException>("because offset exceeds start of stream");
        s.Position.Should().Be(length - 50, "because position should not have changed");
        s.BaseStream.Position.Should().Be(origin + length - 50);
    }

    [Fact]
    public async Task ReadAsync_should_stop_at_region_boundary()
    {
        using var baseStream = new MemoryStream([1, 2, 3, 4]);
        using var regionStream = new RegionStream(baseStream, 2);
        var buffer = new byte[4];

        // Act
        int bytesRead = await regionStream.ReadAsync(buffer, 0, buffer.Length, TestContext.Current.CancellationToken);

        // Assert
        bytesRead.Should().Be(2);
        buffer[0].Should().Be(1);
        buffer[1].Should().Be(2);
        baseStream.Position.Should().Be(2);
    }

    [Fact]
    public async Task ReadAsync_should_honor_cancellation_at_region_end()
    {
        using var baseStream = new MemoryStream([1]);
        using var regionStream = new RegionStream(baseStream, 0);
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();

        // Act
        Func<Task> action = () => regionStream.ReadAsync(new byte[1], 0, 1, cancellationTokenSource.Token);

        // Assert
        await action.Should().ThrowAsync<OperationCanceledException>();
    }

    [Fact]
    public async Task WriteAsync_should_not_write_past_region_boundary()
    {
        using var baseStream = new MemoryStream([1, 2]);
        using var regionStream = new RegionStream(baseStream, 2, false);

        // Act
        Func<Task> action = () => regionStream.WriteAsync(new byte[3], 0, 3, TestContext.Current.CancellationToken);

        // Assert
        await action.Should().ThrowAsync<IOException>();
        baseStream.ToArray().Should().Equal(1, 2);
    }
}
