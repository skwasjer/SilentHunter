using System.Numerics;
using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Dat.Chunks;

/// <summary>
/// </summary>
/// <remarks>
/// See https://www.subsim.com/radioroom/showthread.php?p=1177807#post1177807
/// While I believe poster is on the right track, I believe its bitwise flags instead. However, the names may not be accurate.
/// </remarks>
[Flags]
public enum ModelType : byte
{
#pragma warning disable 1591
    None = 0,
    Animation = 0x2,
    Model = 0x4
#pragma warning restore 1591
}

/// <summary>
/// Represents the model chunk.
/// </summary>
public sealed class ModelChunk : DatChunk
{
    private const int PrimaryChannelIndex = 1;

    /// <summary>
    /// Initializes a new instance of the model chunk.
    /// </summary>
    public ModelChunk()
        : base(DatFile.Magics.Model)
    {
        Type = ModelType.Animation | ModelType.Model;
        Vertices = new Vector3[0];
        TextureCoordinates = new Vector2[0];
        Normals = new Vector3[0];
        VertexIndices = new ushort[0];
        TextureIndices = new UvMap[0];
        MaterialIndices = new byte[0];
    }

    /// <summary>
    /// Gets or sets the model type?
    /// </summary>
    public ModelType Type { get; set; }

    /// <summary>
    /// Gets or sets the vertices.
    /// </summary>
    public IList<Vector3> Vertices { get; set; }

    /// <summary>
    /// Gets or sets the texture coordinates.
    /// </summary>
    public IList<Vector2> TextureCoordinates { get; set; }

    /// <summary>
    /// Gets or sets the normals.
    /// </summary>
    public IList<Vector3> Normals { get; set; }

    /// <summary>
    /// Gets or sets the vertex indices.
    /// </summary>
    public IList<ushort> VertexIndices { get; set; }

    /// <summary>
    /// Gets or sets the texture indices.
    /// </summary>
    public IList<UvMap> TextureIndices { get; set; }

    /// <summary>
    /// Gets or sets the material indices.
    /// </summary>
    public IList<byte> MaterialIndices { get; set; }

    /// <summary>
    /// Gets whether the chunk supports an id field.
    /// </summary>
    public override bool SupportsId { get => true; }

    /// <inheritdoc />
    protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        Id = await reader.ReadUInt64Async(cancellationToken).ConfigureAwait(false);

        Type = await reader.ReadStructAsync<ModelType>(cancellationToken).ConfigureAwait(false);

        (Vector3[] vertices, ushort[] vertexIndices, ushort[] textureIndices, byte[] materialIndices) = await LoadMeshAsync(reader, cancellationToken).ConfigureAwait(false);
        Vertices = vertices;
        VertexIndices = vertexIndices;
        TextureIndices = [new UvMap { Channel = PrimaryChannelIndex, TextureIndices = textureIndices }];
        MaterialIndices = materialIndices;

        TextureCoordinates = await ReadTextureCoordinatesAsync(reader, cancellationToken).ConfigureAwait(false);

        // Loop any remaining data. First 4 bytes per segment are a descriptor.
        while (stream.Position < stream.Length)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Enum.TryParse(await reader.ReadStringAsync(4, cancellationToken).ConfigureAwait(false), true, out MeshDataDescriptor descriptor);
            switch (descriptor)
            {
                case MeshDataDescriptor.TMAP:
                    TextureIndices =
                    [
                        .. TextureIndices,
                        .. await ReadUvMapsAsync(reader, VertexIndices.Count, cancellationToken).ConfigureAwait(false)
                    ];
                    break;

                case MeshDataDescriptor.NORM:
                    Normals = await ReadNormalsAsync(reader, Vertices.Count, cancellationToken).ConfigureAwait(false);
                    break;

                default:
                    throw new SilentHunterParserException($"Unexpected descriptor '{descriptor}'.");
            }
        }
    }

    private static async Task<(Vector3[] Vertices, ushort[] VertexIndices, ushort[] TextureIndices, byte[] MaterialIndices)> LoadMeshAsync(AsyncBinaryReader reader, CancellationToken cancellationToken)
    {
        // Read vertices.
        int vertexCount = await reader.ReadInt32Async(cancellationToken).ConfigureAwait(false);
        var vertices = new Vector3[vertexCount];
        for (int i = 0; i < vertices.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            vertices[i] = await reader.ReadStructAsync<Vector3>(cancellationToken).ConfigureAwait(false);
        }

        // Read faces, texture indices and material index.
        int faceCount = await reader.ReadInt32Async(cancellationToken).ConfigureAwait(false);
        int vertexIndexCount = faceCount * 3;
        var vertexIndices = new ushort[vertexIndexCount];
        var textureIndices = new ushort[vertexIndexCount];
        var materialIndices = new byte[faceCount];
        for (int i = 0; i < vertexIndices.Length; i += 3)
        {
            cancellationToken.ThrowIfCancellationRequested();
            vertexIndices[i] = await reader.ReadUInt16Async(cancellationToken).ConfigureAwait(false);
            vertexIndices[i + 1] = await reader.ReadUInt16Async(cancellationToken).ConfigureAwait(false);
            vertexIndices[i + 2] = await reader.ReadUInt16Async(cancellationToken).ConfigureAwait(false);
            textureIndices[i] = await reader.ReadUInt16Async(cancellationToken).ConfigureAwait(false);
            textureIndices[i + 1] = await reader.ReadUInt16Async(cancellationToken).ConfigureAwait(false);
            textureIndices[i + 2] = await reader.ReadUInt16Async(cancellationToken).ConfigureAwait(false);
            materialIndices[i / 3] = await reader.ReadByteAsync(cancellationToken).ConfigureAwait(false);
        }

        return (vertices, vertexIndices, textureIndices, materialIndices);
    }

    private static async Task<Vector2[]> ReadTextureCoordinatesAsync(AsyncBinaryReader reader, CancellationToken cancellationToken)
    {
        // Read texture coordinates.
        var textureCoordinates = new Vector2[await reader.ReadInt32Async(cancellationToken).ConfigureAwait(false)];
        for (int i = 0; i < textureCoordinates.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            textureCoordinates[i] = await reader.ReadStructAsync<Vector2>(cancellationToken).ConfigureAwait(false);
        }

        return textureCoordinates;
    }

    private static async Task<UvMap[]> ReadUvMapsAsync(AsyncBinaryReader reader, int vertexCount, CancellationToken cancellationToken)
    {
        byte mapCount = await reader.ReadByteAsync(cancellationToken).ConfigureAwait(false);

        var uvMaps = new UvMap[mapCount];
        for (int i = 0; i < uvMaps.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            byte channel = await reader.ReadByteAsync(cancellationToken).ConfigureAwait(false);
            ushort[] textureIndices = new ushort[vertexCount];
            for (int j = 0; j < textureIndices.Length; j++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                textureIndices[j] = await reader.ReadUInt16Async(cancellationToken).ConfigureAwait(false);
            }

            uvMaps[i] = new UvMap
            {
                Channel = channel,
                TextureIndices = textureIndices
            };
        }

        return uvMaps;
    }

    private static async Task<Vector3[]> ReadNormalsAsync(AsyncBinaryReader reader, int vertexCount, CancellationToken cancellationToken)
    {
        var normals = new Vector3[vertexCount];
        for (int i = 0; i < normals.Length; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            normals[i] = await reader.ReadStructAsync<Vector3>(cancellationToken).ConfigureAwait(false);
        }

        return normals;
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        await writer.WriteUInt64Async(Id, cancellationToken).ConfigureAwait(false);

        await writer.WriteStructAsync(Type, cancellationToken).ConfigureAwait(false);

        UvMap uvMap = TextureIndices.Any(ti => ti.Channel == PrimaryChannelIndex)
            ? TextureIndices.First(ti => ti.Channel == PrimaryChannelIndex)
            : TextureIndices.First();
        await WriteMeshAsync(writer, Vertices, VertexIndices, uvMap.TextureIndices ?? Array.Empty<ushort>(), MaterialIndices, cancellationToken).ConfigureAwait(false);

        await WriteTextureCoordinatesAsync(writer, TextureCoordinates, cancellationToken).ConfigureAwait(false);

        await WriteUvMapsAsync(writer, TextureIndices, cancellationToken).ConfigureAwait(false);

        await WriteNormalsAsync(writer, Normals, cancellationToken).ConfigureAwait(false);
    }

    private static async Task WriteMeshAsync
    (
        AsyncBinaryWriter writer,
        ICollection<Vector3> vertices,
        IList<ushort> vertexIndices,
        IList<ushort> textureIndices,
        IList<byte> materialIndices,
        CancellationToken cancellationToken)
    {
        await writer.WriteInt32Async(vertices.Count, cancellationToken).ConfigureAwait(false);
        foreach (Vector3 vector in vertices)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteStructAsync(vector, cancellationToken).ConfigureAwait(false);
        }

        int faceCount = vertexIndices.Count / 3;
        await writer.WriteInt32Async(faceCount, cancellationToken).ConfigureAwait(false);

        for (int i = 0; i < vertexIndices.Count; i += 3)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteUInt16Async(vertexIndices[i], cancellationToken).ConfigureAwait(false);
            await writer.WriteUInt16Async(vertexIndices[i + 1], cancellationToken).ConfigureAwait(false);
            await writer.WriteUInt16Async(vertexIndices[i + 2], cancellationToken).ConfigureAwait(false);
            await writer.WriteUInt16Async(textureIndices[i], cancellationToken).ConfigureAwait(false);
            await writer.WriteUInt16Async(textureIndices[i + 1], cancellationToken).ConfigureAwait(false);
            await writer.WriteUInt16Async(textureIndices[i + 2], cancellationToken).ConfigureAwait(false);
            await writer.WriteByteAsync(materialIndices[i / 3], cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task WriteTextureCoordinatesAsync(AsyncBinaryWriter writer, ICollection<Vector2> textureCoordinates, CancellationToken cancellationToken)
    {
        await writer.WriteInt32Async(textureCoordinates.Count, cancellationToken).ConfigureAwait(false);
        foreach (Vector2 texV in textureCoordinates)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteStructAsync(texV, cancellationToken).ConfigureAwait(false);
        }
    }

    private static async Task WriteUvMapsAsync(AsyncBinaryWriter writer, ICollection<UvMap> textureIndices, CancellationToken cancellationToken)
    {
        if (textureIndices is not { Count: > 1 })
        {
            return;
        }

        await writer.WriteStringAsync(nameof(MeshDataDescriptor.TMAP), false, cancellationToken).ConfigureAwait(false);

        // Write number of channels.
        await writer.WriteByteAsync((byte)(textureIndices.Count - 1), cancellationToken).ConfigureAwait(false);

        // Write indices for all channels except the first (since this channel is saved with SaveMesh).
        foreach (UvMap uvMap in textureIndices.Skip(1))
        {
            cancellationToken.ThrowIfCancellationRequested();
            // Write map channel index.
            await writer.WriteByteAsync(uvMap.Channel, cancellationToken).ConfigureAwait(false);
            foreach (ushort index in uvMap.TextureIndices)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await writer.WriteUInt16Async(index, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    private static async Task WriteNormalsAsync(AsyncBinaryWriter writer, ICollection<Vector3> normals, CancellationToken cancellationToken)
    {
        if (normals is not { Count: > 0 })
        {
            return;
        }

        await writer.WriteStringAsync(nameof(MeshDataDescriptor.NORM), false, cancellationToken).ConfigureAwait(false);
        foreach (Vector3 normal in normals)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteStructAsync(normal, cancellationToken).ConfigureAwait(false);
        }
    }
}
