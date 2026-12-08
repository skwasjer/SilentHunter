using SilentHunter.Testing.FluentAssertions;

namespace SilentHunter.FileFormats.Dat.Chunks;

public class LabelChunkTests
{
    [Fact]
    public void Should_not_support_id()
    {
        ulong id = unchecked((ulong)DateTime.Now.Ticks);

        // Act
        Action act = () => new LabelChunk().Id = id;

        // Assert
        act.Should().Throw<Exception>();
    }

    [Fact]
    public void Should_support_parent_id()
    {
        ulong id = unchecked((ulong)DateTime.Now.Ticks);

        // Act
        Action act = () => new LabelChunk().ParentId = id;

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void When_creating_new_instance_should_set_defaults()
    {
        var newInstance = new LabelChunk();
        var compareToInstance = new LabelChunk
        {
            ParentFile = null,
            FileOffset = 0,
            Magic = DatFile.Magics.Label,
            ParentId = 0,
            SubType = 0,
            Text = null
        };

        // Assert
        newInstance.Should().BeEquivalentTo(compareToInstance);
    }

    [Fact]
    public async Task When_serializing_should_produce_correct_binary_data()
    {
        byte[] expectedRawData = [0x7b, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x54, 0x68, 0x69, 0x73, 0x20, 0x69, 0x73, 0x20, 0x6d, 0x79, 0x20, 0x6c, 0x61, 0x62, 0x65, 0x6c, 0x00];
        var chunk = new LabelChunk { ParentId = 123, Text = "This is my label" };

        using var ms = new MemoryStream();
        // Act
        await chunk.SerializeAsync(ms, false, TestContext.Current.CancellationToken);

        // Assert
        ms.ToArray().Should().BeEquivalentTo(expectedRawData);
    }

    [Theory]
    [InlineData("my label")]
    [InlineData("")]
    [InlineData(null)]
    public async Task When_serializing_and_then_deserializing_should_produce_equivalent(string? label)
    {
        var chunk = new LabelChunk { ParentId = 123, Text = label! };

        using var ms = new MemoryStream();
        await chunk.SerializeAsync(ms, false, TestContext.Current.CancellationToken);
        byte[] sourceBytes = ms.ToArray();
        ms.Position = 0;

        // Act
        var deserializedChunk = new LabelChunk();
        await deserializedChunk.DeserializeAsync(ms, false, TestContext.Current.CancellationToken);

        // Assert
        deserializedChunk.Should().BeEquivalentTo(chunk);
        ms.Should().BeEof();

        using var serialized = new MemoryStream();
        await deserializedChunk.SerializeAsync(serialized, false, TestContext.Current.CancellationToken);
        serialized.ToArray().Should().Equal(sourceBytes);
    }

    [Fact]
    public async Task DeserializeAsync_should_clear_text_when_reused_for_chunk_without_text()
    {
        var chunk = new LabelChunk { Text = "Previous label" };
        using var stream = new MemoryStream();
        await chunk.SerializeAsync(stream, false, TestContext.Current.CancellationToken);
        stream.Position = 0;
        await chunk.DeserializeAsync(stream, false, TestContext.Current.CancellationToken);
        chunk.Text.Should().Be("Previous label");

        stream.SetLength(0);
        using (var writer = new BinaryWriter(stream, FileEncoding.Default, leaveOpen: true))
        {
            writer.Write(123UL);
        }

        stream.Position = 0;

        // Act
        await chunk.DeserializeAsync(stream, false, TestContext.Current.CancellationToken);

        // Assert
        chunk.Text.Should().BeNull();
    }

    [Fact]
    public async Task Given_stream_contains_more_data_than_chunk_needs_should_advance_to_end()
    {
        var chunk = new LabelChunk { Text = "label" };
        using var ms = new MemoryStream();
        await chunk.SerializeAsync(ms, false, TestContext.Current.CancellationToken);
        // Add garbage to end.
        ms.Write([0x1, 0x2], 0, 2);
        ms.Position = 0;

        // Act
        await chunk.DeserializeAsync(ms, false, TestContext.Current.CancellationToken);

        // Assert
        ms.Should().BeEof();
    }
}
