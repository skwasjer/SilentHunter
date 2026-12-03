#if DEBUG
using SilentHunter.FileFormats.Dat.Chunks.Partial;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class Animation1ChunkTests
{
    [Fact]
    public async Task SerializeAsync_should_preserve_ids_and_name_when_round_tripped()
    {
        var chunk = new Animation1Chunk
        {
            Id = 0x11223344,
            ParentId = 0x55667788,
            Name = "Animation"
        };
        using var stream = new MemoryStream();

        // Act
        await chunk.SerializeAsync(stream, false, TestContext.Current.CancellationToken);
        stream.Position = 0;
        var deserializedChunk = new Animation1Chunk();
        await deserializedChunk.DeserializeAsync(stream, false, TestContext.Current.CancellationToken);

        // Assert
        deserializedChunk.Id.Should().Be(chunk.Id);
        deserializedChunk.ParentId.Should().Be(chunk.ParentId);
        deserializedChunk.Name.Should().Be(chunk.Name);
    }
}
#endif