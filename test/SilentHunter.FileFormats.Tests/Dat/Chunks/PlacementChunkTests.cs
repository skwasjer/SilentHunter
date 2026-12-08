using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class PlacementChunkTests
{
    [Fact]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_binary_bytes()
    {
        byte[] payload = ArrangePayload(writer =>
        {
            writer.Write(1UL);
            writer.Write(2UL);
            writer.Write(3UL);
            WriteZeroFloats(writer, 6);
        });

        await AssertRoundtripAsync(new PlacementChunk(), 0, payload);
    }
}