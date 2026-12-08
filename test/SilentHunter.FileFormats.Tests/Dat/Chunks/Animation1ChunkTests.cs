#if DEBUG
using SilentHunter.FileFormats.Dat.Chunks.Partial;
using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class Animation1ChunkTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_absent_or_empty_name(string? name)
    {
        byte[] payload = ArrangePayload(writer =>
        {
            writer.Write(1U);
            writer.Write(2U);
            if (name is not null)
            {
                writer.Write(FileEncoding.Default.GetBytes(name + '\0'));
            }
        });

        await AssertRoundtripAsync(new Animation1Chunk(), 0, payload);
    }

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
