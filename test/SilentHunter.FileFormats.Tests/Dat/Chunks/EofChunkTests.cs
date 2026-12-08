using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class EofChunkTests
{
    [Fact]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_empty_chunk()
    {
        await AssertRoundtripAsync(new EofChunk(), 0, []);
    }
}