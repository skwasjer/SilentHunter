using System.Diagnostics.CodeAnalysis;
using SilentHunter.Testing.IO;
using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public sealed class UnknownChunkTests
{
    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task DeserializeAsync_should_read_entire_payload_when_stream_returns_partial_reads()
    {
        using var stream = new OneByteAtATimeStream([0, 0, 0, 0, 3, 0, 0, 0, 0xA1, 0xB2, 0xC3]);
        var chunk = new DatChunk(0);

        // Act
        await chunk.DeserializeAsync(stream, includeHeader: true, TestContext.Current.CancellationToken);

        // Assert
        chunk.Bytes.Should().Equal(0xA1, 0xB2, 0xC3);
        stream.Position.Should().Be(stream.Length);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task DeserializeAsync_should_throw_end_of_stream_when_payload_ends_early()
    {
        using var stream = new TruncatedPayloadStream([0, 0, 0, 0, 3, 0, 0, 0, 0xA1]);
        var chunk = new DatChunk(0);

        // Act
        Func<Task> deserialize = () => chunk.DeserializeAsync(stream, includeHeader: true, TestContext.Current.CancellationToken);

        // Assert
        await deserialize.Should().ThrowAsync<EndOfStreamException>();
    }

    [Fact]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_unknown_payload()
    {
        await AssertRoundtripAsync(new DatChunk((DatFile.Magics)(-1)), 0, [0xA1, 0xB2, 0xC3]);
    }
}
