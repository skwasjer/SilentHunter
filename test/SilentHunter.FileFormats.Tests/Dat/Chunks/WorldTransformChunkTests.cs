#if DEBUG
using SilentHunter.FileFormats.Dat.Chunks.Partial;
using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class WorldTransformChunkTests
{
    [Fact]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_binary_bytes()
    {
        byte[] payload = ArrangePayload(writer => WriteZeroFloats(writer, 6));

        await AssertRoundtripAsync(new WorldTransformChunk(), 0, payload);
    }
}
#endif