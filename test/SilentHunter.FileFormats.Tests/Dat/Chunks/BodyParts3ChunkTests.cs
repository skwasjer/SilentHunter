#if DEBUG
using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class BodyParts3ChunkTests
{
    [Fact]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_binary_bytes()
    {
        byte[] payload = ArrangePayload(writer =>
        {
            writer.Write(1U);
            writer.Write(2U);
            writer.Write((byte)0xA2);
        });

        await AssertRoundtripAsync(new BodyParts3Chunk(), 0, payload);
    }
}
#endif
