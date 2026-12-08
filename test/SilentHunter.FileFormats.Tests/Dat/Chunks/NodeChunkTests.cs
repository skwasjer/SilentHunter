using SilentHunter.FileFormats.Dat.Chunks.Partial;
using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class NodeChunkTests
{
    public static TheoryData<string, int, byte[]> RoundtripCases { get; } = new()
    {
        { "base node", 0, NodePayload(0) },
        { "ambient light", 2, NodePayload(2) },
        { "omni light", 2, NodePayload(2, LightType.Omni) },
        { "interior", 3, NodePayload(3) },
        { "empty animation data", 100, NodePayload(100) },
        { "animation data", 100, NodePayload(100, animationData: [17, -4]) },
        { "material reference", 0, NodePayload(0, materials: [5UL]) }
    };

    [Theory]
    [MemberData(nameof(RoundtripCases))]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_binary_bytes(string caseName, int subType, byte[] payload)
    {
        await AssertRoundtripAsync(new NodeChunk(), subType, payload, caseName);
    }

    private static byte[] NodePayload(int subType, LightType lightType = LightType.Ambient, ulong[]? materials = null, int[]? animationData = null)
    {
        return ArrangePayload(writer =>
        {
            writer.Write(0UL);
            writer.Write(0UL);
            writer.Write(0UL);
            writer.Write((byte)0xA5);
            writer.Write((byte)1);
            WriteZeroFloats(writer, 6);
            writer.Write(materials?.Length ?? 0);
            if (materials is { Length: > 0 })
            {
                foreach (ulong material in materials)
                {
                    writer.Write(material);
                }
            }
            else
            {
                writer.Write(0UL);
            }

            switch (subType)
            {
                case 2:
                    writer.Write(0U);
                    writer.Write((int)lightType);
                    writer.Write((byte)0);
                    writer.Write((byte)0);
                    writer.Write((byte)0);
                    writer.Write((byte)0);
                    writer.Write(0f);
                    if (lightType == LightType.Omni)
                    {
                        writer.Write(0f);
                    }

                    break;

                case 3:
                    writer.Write(new byte[33]);
                    break;

                case 100:
                    writer.Write(animationData?.Length ?? 0);
                    if (animationData is not null)
                    {
                        foreach (int value in animationData)
                        {
                            writer.Write(value);
                        }
                    }

                    break;
            }
        });
    }
}
