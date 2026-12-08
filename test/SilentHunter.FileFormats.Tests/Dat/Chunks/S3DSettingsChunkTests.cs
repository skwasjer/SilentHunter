using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class S3DSettingsChunkTests
{
    [Fact]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_binary_bytes()
    {
        await AssertRoundtripAsync(new S3DSettingsChunk(), -1, [0x10, 0x20]);
    }
}