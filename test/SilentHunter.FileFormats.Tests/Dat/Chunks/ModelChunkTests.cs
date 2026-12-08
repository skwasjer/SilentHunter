using System.Numerics;
using SilentHunter.FileFormats.FluentAssertions;
using SilentHunter.Testing.Extensions;
using SilentHunter.Testing.FluentAssertions;
using static SilentHunter.FileFormats.Dat.Chunks.DatChunkBinaryRoundtripTestHelper;

namespace SilentHunter.FileFormats.Dat.Chunks;

public class ModelChunkTests
{
    [Fact]
    public void Should_support_id()
    {
        ulong id = unchecked((ulong)DateTime.Now.Ticks);

        // Act
        Action act = () => new ModelChunk().Id = id;

        // Assert
        act.Should().NotThrow();
    }

    [Fact]
    public void Should_not_support_parent_id()
    {
        ulong id = unchecked((ulong)DateTime.Now.Ticks);

        // Act
        Action act = () => new ModelChunk().ParentId = id;

        // Assert
        act.Should().Throw<Exception>();
    }

    [Fact]
    public void When_creating_new_instance_should_set_defaults()
    {
        var newInstance = new ModelChunk();
        var compareToInstance = new ModelChunk
        {
            ParentFile = null,
            FileOffset = 0,
            Magic = DatFile.Magics.Model,
            Id = 0,
            SubType = 0,
            MaterialIndices = new byte[0],
            Normals = new Vector3[0],
            TextureCoordinates = new Vector2[0],
            TextureIndices = new UvMap[0],
            VertexIndices = new ushort[0],
            Vertices = new Vector3[0]
        };

        // Assert
        newInstance.Should().BeEquivalentTo(compareToInstance);
    }

    [Theory]
    [InlineData(true, "ModelWithNormals.chunkdata")]
    [InlineData(false, "Model.chunkdata")]
    public async Task Given_raw_chunk_data_when_deserializing_should_load_model(bool includeNormals, string resourceName)
    {
        byte[] rawChunkData = (GetType().Assembly.GetManifestResourceStream(GetType(), resourceName)
            ?? throw new InvalidOperationException($"Embedded model test data '{resourceName}' was not found.")).ToArray();

        ModelChunk expectedChunk = GetPopulatedModelChunk(includeNormals);

        using var ms = new MemoryStream(rawChunkData);
        // Act
        var deserializedChunk = new ModelChunk();
        await deserializedChunk.DeserializeAsync(ms, false, TestContext.Current.CancellationToken);

        // Assert
        // For purpose of test, we use a very lax epsilon, since our vectors above are not remotely as precise as the binary representation.
        deserializedChunk.Should()
            .BeEquivalentTo(expectedChunk,
                opts =>
                    opts.Using(new VectorEquivalencyStep<Vector3>(0.0000005f))
                        .Using(new VectorEquivalencyStep<Vector2>(0.0000005f)));
        ms.Should().BeEof();
    }

    [Fact]
    public async Task DeserializeAsync_should_defer_cancellation_requested_during_parsing_until_return()
    {
        ModelChunk modelChunk = GetPopulatedModelChunk();
        modelChunk.Vertices = Enumerable.Range(0, 128).Select(i => new Vector3(i, i + 1, i + 2)).ToArray();
        modelChunk.VertexIndices = [0, 1, 2];
        modelChunk.TextureIndices = [new UvMap(1, [0, 0, 0])];
        modelChunk.MaterialIndices = [0];
        modelChunk.TextureCoordinates = Array.Empty<Vector2>();
        modelChunk.Normals = Array.Empty<Vector3>();

        using var payloadStream = new MemoryStream();
        await modelChunk.SerializeAsync(payloadStream, false, TestContext.Current.CancellationToken);
        using var cancellationTokenSource = new CancellationTokenSource();
        using var stream = new CancellationOnReadMemoryStream(payloadStream.ToArray(), cancellationTokenSource, 14);
        var deserializedChunk = new ModelChunk();

        // Act
        Func<Task> act = () => deserializedChunk.DeserializeAsync(stream, false, cancellationTokenSource.Token);

        // Assert
        await act.Should().NotThrowAsync();
        cancellationTokenSource.IsCancellationRequested.Should().BeTrue();
        stream.Position.Should().Be(stream.Length);
    }

    [Fact]
    public async Task DeserializeAsync_should_observe_cancellation_at_entry()
    {
        using var stream = new MemoryStream(new byte[32]);
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        var modelChunk = new ModelChunk();

        // Act
        Func<Task> act = () => modelChunk.DeserializeAsync(stream, false, cancellationTokenSource.Token);

        // Assert
        await act.Should().ThrowAsync<OperationCanceledException>();
        stream.Position.Should().Be(0);
    }

    [Fact]
    public async Task DeserializeAsync_should_clear_normals_when_reused_for_model_without_normals()
    {
        using var stream = new MemoryStream();
        await GetPopulatedModelChunk(withNormals: true).SerializeAsync(stream, false, TestContext.Current.CancellationToken);
        var chunk = new ModelChunk();
        stream.Position = 0;
        await chunk.DeserializeAsync(stream, false, TestContext.Current.CancellationToken);
        chunk.Normals.Should().NotBeEmpty();

        stream.SetLength(0);
        await GetPopulatedModelChunk(withNormals: false).SerializeAsync(stream, false, TestContext.Current.CancellationToken);
        stream.Position = 0;

        // Act
        await chunk.DeserializeAsync(stream, false, TestContext.Current.CancellationToken);

        // Assert
        chunk.Normals.Should().BeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task Given_model_when_serializing_and_deserializing_should_produce_same_model(bool includeNormals)
    {
        ModelChunk chunk = GetPopulatedModelChunk(includeNormals);

        using var ms = new MemoryStream();
        await chunk.SerializeAsync(ms, false, TestContext.Current.CancellationToken);
        ms.Position = 0;

        // Act
        var deserializedChunk = new ModelChunk();
        await deserializedChunk.DeserializeAsync(ms, false, TestContext.Current.CancellationToken);

        // Assert
        deserializedChunk.Should()
            .BeEquivalentTo(chunk,
                opts =>
                    opts.Using(new VectorEquivalencyStep<Vector3>(float.Epsilon))
                        .Using(new VectorEquivalencyStep<Vector2>(float.Epsilon)));
        ms.Should().BeEof();
    }

    [Fact]
    public async Task SerializeAsync_should_preserve_reordered_uv_maps_when_round_tripped()
    {
        var chunk = new ModelChunk
        {
            Vertices = [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0)],
            VertexIndices = [0, 1, 2],
            MaterialIndices = [0],
            TextureCoordinates = [],
            TextureIndices =
            [
                new UvMap(7, [2, 1, 0]),
                new UvMap(1, [0, 1, 2]),
                new UvMap(4, [1, 2, 0]),
                new UvMap(2, [2, 0, 1])
            ]
        };
        using var stream = new MemoryStream();

        // Act
        await chunk.SerializeAsync(stream, false, TestContext.Current.CancellationToken);
        stream.Position = 0;
        var deserializedChunk = new ModelChunk();
        await deserializedChunk.DeserializeAsync(stream, false, TestContext.Current.CancellationToken);

        // Assert
        deserializedChunk.TextureIndices.Select(map => map.Channel).Should().Equal(1, 7, 4, 2);
        deserializedChunk.TextureIndices.Single(map => map.Channel == 1).TextureIndices.Should().Equal(0, 1, 2);
        deserializedChunk.TextureIndices.Single(map => map.Channel == 7).TextureIndices.Should().Equal(2, 1, 0);
        deserializedChunk.TextureIndices.Single(map => map.Channel == 4).TextureIndices.Should().Equal(1, 2, 0);
        deserializedChunk.TextureIndices.Single(map => map.Channel == 2).TextureIndices.Should().Equal(2, 0, 1);
        stream.Should().BeEof();
    }

    [Fact]
    public async Task SerializeAsync_should_use_first_uv_map_when_primary_channel_is_absent()
    {
        var chunk = new ModelChunk
        {
            Id = 0x1122334455667788,
            Vertices = [new Vector3(0, 0, 0), new Vector3(1, 0, 0), new Vector3(0, 1, 0)],
            VertexIndices = [0, 1, 2],
            MaterialIndices = [0],
            TextureCoordinates = [],
            TextureIndices =
            [
                new UvMap(2, [2, 1, 0]),
                new UvMap(3, [0, 2, 1]),
                new UvMap(4, [1, 2, 0])
            ]
        };
        using var stream = new MemoryStream();

        // Act
        await chunk.SerializeAsync(stream, false, TestContext.Current.CancellationToken);

        using var expectedStream = new MemoryStream();
        using (var writer = new BinaryWriter(expectedStream, FileEncoding.Default, leaveOpen: true))
        {
            writer.Write(chunk.Id);
            writer.Write((byte)chunk.Type);
            writer.Write(3);
            writer.Write(0f);
            writer.Write(0f);
            writer.Write(0f);
            writer.Write(1f);
            writer.Write(0f);
            writer.Write(0f);
            writer.Write(0f);
            writer.Write(1f);
            writer.Write(0f);
            writer.Write(1);
            writer.Write((ushort)0);
            writer.Write((ushort)1);
            writer.Write((ushort)2);
            writer.Write((ushort)2);
            writer.Write((ushort)1);
            writer.Write((ushort)0);
            writer.Write((byte)0);
            writer.Write(0);
            writer.Write(new byte[] { 0x54, 0x4D, 0x41, 0x50 });
            writer.Write((byte)2);
            writer.Write((byte)3);
            writer.Write((ushort)0);
            writer.Write((ushort)2);
            writer.Write((ushort)1);
            writer.Write((byte)4);
            writer.Write((ushort)1);
            writer.Write((ushort)2);
            writer.Write((ushort)0);
        }

        stream.ToArray().Should().Equal(expectedStream.ToArray());
        stream.Position = 0;
        var deserializedChunk = new ModelChunk();
        await deserializedChunk.DeserializeAsync(stream, false, TestContext.Current.CancellationToken);

        // Assert
        deserializedChunk.TextureIndices.Select(map => map.Channel).Should().Equal(1, 3, 4);
        deserializedChunk.TextureIndices[0].TextureIndices.Should().Equal(2, 1, 0);
        deserializedChunk.TextureIndices[1].TextureIndices.Should().Equal(0, 2, 1);
        deserializedChunk.TextureIndices[2].TextureIndices.Should().Equal(1, 2, 0);
        stream.Should().BeEof();
    }

    [Theory]
    [InlineData("ModelWithNormals.chunkdata")]
    [InlineData("Model.chunkdata")]
    public async Task Given_raw_chunk_data_when_deserializing_and_serializing_should_produce_same_binary_representation(string resourceName)
    {
        byte[] rawChunkData = (GetType().Assembly.GetManifestResourceStream(GetType(), resourceName)
            ?? throw new InvalidOperationException($"Embedded model test data '{resourceName}' was not found.")).ToArray();
        var chunk = new ModelChunk();

        using var ms = new MemoryStream(rawChunkData);
        await chunk.DeserializeAsync(ms, false, TestContext.Current.CancellationToken);
        // Clear out stream.
        ms.SetLength(0);

        // Act
        await chunk.SerializeAsync(ms, false, TestContext.Current.CancellationToken);

        // Assert
        ms.ToArray().Should().Equal(rawChunkData);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task DeserializeAsync_then_SerializeAsync_should_preserve_empty_model_with_optional_texture_map(bool includeTextureMap)
    {
        byte[] payload = ArrangePayload(writer =>
        {
            writer.Write(0UL);
            writer.Write((byte)0);
            writer.Write(0);
            writer.Write(0);
            writer.Write(0);
            if (includeTextureMap)
            {
                writer.Write(System.Text.Encoding.ASCII.GetBytes("TMAP"));
                writer.Write((byte)1);
                writer.Write((byte)2);
            }
        });

        await AssertRoundtripAsync(new ModelChunk(), 0, payload);
    }

    /// <summary>
    /// Returns a bogus model chunk that is similar to the one stored in "Model.chunkdata" and "ModelWithNormals.chunkdata" stream. There is some precision loss in this model however.
    /// </summary>
    private static ModelChunk GetPopulatedModelChunk(bool withNormals = false)
    {
        return new ModelChunk
        {
            Id = 0x2e1c19768305903d,
            MaterialIndices = new byte[16],
            Normals = withNormals ? new[] { new Vector3(0f, -0.5589384f, -0.1626943f), new Vector3(0f, -0.5595705f, 0.1622064f), new Vector3(-0.1624507f, -0.5592543f, -0.0002439159f), new Vector3(0f, 0.0001958847f, 0.1622064f), new Vector3(-0.1624507f, 0.0005121231f, -0.0002439159f), new Vector3(0f, 0.0008279801f, -0.1626943f), new Vector3(0f, -1.261157f, 0.1622065f), new Vector3(-0.1624507f, -1.260841f, -0.0002439159f), new Vector3(0f, -1.260525f, -0.1626943f), new Vector3(0.1624507f, 0.0005121231f, -0.0002439159f), new Vector3(0.1624507f, -0.5592543f, -0.0002439159f), new Vector3(0.1624507f, -1.260841f, -0.0002439159f) } : new Vector3[0],
            TextureCoordinates = [new Vector2(0.005930096f, 0.8524942f), new Vector2(0.03132344f, 0.7459748f), new Vector2(0.005928968f, 0.7459748f), new Vector2(0.03132456f, 0.8524942f), new Vector2(0.0821135f, 0.8524941f), new Vector2(0.1075068f, 0.7459747f), new Vector2(0.08211233f, 0.7459747f), new Vector2(0.1075079f, 0.8524941f), new Vector2(0.004882118f, 0.9978725f), new Vector2(0.03022239f, 0.8587411f), new Vector2(0.004880993f, 0.8587412f), new Vector2(0.03022351f, 0.9978725f), new Vector2(0.0809064f, 0.9978724f), new Vector2(0.1062466f, 0.8587409f), new Vector2(0.08090524f, 0.858741f), new Vector2(0.1062478f, 0.9978724f), new Vector2(0.08420019f, 0.7459748f), new Vector2(0.1095935f, 0.8524942f), new Vector2(0.1095947f, 0.7459748f), new Vector2(0.08419906f, 0.8524942f), new Vector2(0.008016853f, 0.7459747f), new Vector2(0.03341012f, 0.8524941f), new Vector2(0.03341129f, 0.7459747f), new Vector2(0.00801569f, 0.8524941f), new Vector2(0.6750224f, 0.7376471f), new Vector2(0.6560723f, 0.806747f), new Vector2(0.6750224f, 0.8067329f), new Vector2(0.6560723f, 0.7376611f), new Vector2(0.4480654f, 0.009885192f), new Vector2(0.4346656f, 0.07898527f), new Vector2(0.4480654f, 0.07897115f), new Vector2(0.4346656f, 0.009899437f), new Vector2(0.5069904f, 0.4297114f), new Vector2(0.4880401f, 0.5204267f), new Vector2(0.5069904f, 0.5204126f), new Vector2(0.4880401f, 0.4297255f), new Vector2(0.5922109f, 0.4352057f), new Vector2(0.578811f, 0.525921f), new Vector2(0.5922109f, 0.5259069f), new Vector2(0.578811f, 0.4352198f), new Vector2(-5.540406E-08f, -0.2674973f), new Vector2(-0.896256f, 0.1037441f), new Vector2(-0.8962559f, 1.896256f), new Vector2(1.669251E-07f, 2.267497f)],
            TextureIndices = [new UvMap(1, [0, 1, 2, 0, 3, 1, 4, 5, 6, 4, 7, 5, 8, 9, 10, 8, 11, 9, 12, 13, 14, 12, 15, 13, 16, 17, 18, 19, 17, 16, 20, 21, 22, 23, 21, 20, 9, 8, 10, 11, 8, 9, 13, 12, 14, 15, 12, 13]), new UvMap(2, [24, 25, 26, 24, 27, 25, 28, 29, 30, 28, 31, 29, 32, 33, 34, 32, 35, 33, 36, 37, 38, 36, 39, 37, 25, 24, 26, 27, 24, 25, 29, 28, 30, 31, 28, 29, 33, 32, 34, 35, 32, 33, 37, 36, 38, 39, 36, 37]), new UvMap(3, [40, 41, 40, 40, 41, 41, 42, 43, 42, 42, 43, 43, 40, 41, 40, 40, 41, 41, 42, 43, 42, 42, 43, 43, 41, 40, 40, 41, 40, 41, 43, 42, 42, 43, 42, 43, 41, 40, 40, 41, 40, 41, 43, 42, 42, 43, 42, 43])],
            VertexIndices = [1, 4, 3, 1, 2, 4, 2, 5, 4, 2, 0, 5, 6, 2, 1, 6, 7, 2, 7, 0, 2, 7, 8, 0, 9, 1, 3, 10, 1, 9, 5, 10, 9, 0, 10, 5, 10, 6, 1, 11, 6, 10, 0, 11, 10, 8, 11, 0],
            Vertices = [new Vector3(0f, -0.5589384f, -0.1626943f), new Vector3(0f, -0.5595705f, 0.1622064f), new Vector3(-0.1624507f, -0.5592543f, -0.0002439159f), new Vector3(0f, 0.0001958847f, 0.1622064f), new Vector3(-0.1624507f, 0.0005121231f, -0.0002439159f), new Vector3(0f, 0.0008279801f, -0.1626943f), new Vector3(0f, -1.261157f, 0.1622065f), new Vector3(-0.1624507f, -1.260841f, -0.0002439159f), new Vector3(0f, -1.260525f, -0.1626943f), new Vector3(0.1624507f, 0.0005121231f, -0.0002439159f), new Vector3(0.1624507f, -0.5592543f, -0.0002439159f), new Vector3(0.1624507f, -1.260841f, -0.0002439159f)]
        };
    }

    private sealed class CancellationOnReadMemoryStream(byte[] buffer, CancellationTokenSource cancellationTokenSource, long cancelAtPosition) : MemoryStream(buffer)
    {
        private bool _isCanceled;

        public override int Read(byte[] buffer, int offset, int count)
        {
            int bytesRead = base.Read(buffer, offset, count);
            CancelIfAtPosition();
            return bytesRead;
        }

#if NET8_0_OR_GREATER
        public override int Read(Span<byte> buffer)
        {
            int bytesRead = base.Read(buffer);
            CancelIfAtPosition();
            return bytesRead;
        }
#endif

        private void CancelIfAtPosition()
        {
            if (_isCanceled || Position < cancelAtPosition)
            {
                return;
            }

            _isCanceled = true;
            cancellationTokenSource.Cancel();
        }
    }
}
