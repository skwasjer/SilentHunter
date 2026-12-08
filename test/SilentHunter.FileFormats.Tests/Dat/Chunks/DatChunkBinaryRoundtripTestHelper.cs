using System.Text;
using SilentHunter.Testing.FluentAssertions;

namespace SilentHunter.FileFormats.Dat.Chunks;

internal static class DatChunkBinaryRoundtripTestHelper
{
    public static async Task AssertRoundtripAsync(DatChunk chunk, int subType, byte[] payload, string? caseName = null)
    {
        byte[] sourceBytes = ArrangePayload(writer =>
        {
            writer.Write(subType);
            writer.Write(payload.Length);
            writer.Write(payload);
        });
        using var source = new MemoryStream(sourceBytes);

        await chunk.DeserializeAsync(source, includeHeader: true, TestContext.Current.CancellationToken);
        using var serialized = new MemoryStream();
        await chunk.SerializeAsync(serialized, includeHeader: true, TestContext.Current.CancellationToken);

        serialized.ToArray().Should().Equal(sourceBytes, $"round-tripping {caseName ?? chunk.GetType().Name} should preserve every byte");
    }

    public static byte[] ArrangePayload(Action<BinaryWriter> write)
    {
        using var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, Encoding.Default, leaveOpen: true))
        {
            write(writer);
        }

        return stream.ToArray();
    }

    public static void WriteZeroFloats(BinaryWriter writer, int count)
    {
        for (int i = 0; i < count; i++)
        {
            writer.Write(0f);
        }
    }
}
