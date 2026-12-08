using System.Text;
using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class BodyPartsChunkTests
{
    [Fact]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_empty_and_non_empty_names()
    {
        byte[] payload = ArrangePayload(writer =>
        {
            writer.Write(1U);
            writer.Write(2);
            writer.Write((byte)0);
            writer.Write(Encoding.Default.GetBytes("part\0"));
        });

        await AssertRoundtripAsync(new BodyPartsChunk(), 0, payload);
    }
}