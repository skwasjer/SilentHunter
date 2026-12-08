using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class BoneInfluencesChunkTests
{
    [Fact]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_chunk_with_no_entries()
    {
        byte[] payload = ArrangePayload(writer =>
        {
            writer.Write(1U);
            writer.Write(2U);
            writer.Write(0);
        });

        await AssertRoundtripAsync(new BoneInfluencesChunk(), 0, payload);
    }
}