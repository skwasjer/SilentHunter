#nullable enable
using System.Numerics;
using SilentHunter.FileFormats.Extensions;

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
        Vertices = Array.Empty<Vector3>();
        TextureCoordinates = Array.Empty<Vector2>();
        Normals = Array.Empty<Vector3>();
        VertexIndices = Array.Empty<ushort>();
        TextureIndices = Array.Empty<UvMap>();
        MaterialIndices = Array.Empty<byte>();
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
    protected override Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var reader = new BinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        Id = reader.ReadUInt64();

        Type = reader.ReadStruct<ModelType>();

        (Vector3[] vertices, ushort[] vertexIndices, ushort[] textureIndices, byte[] materialIndices) = LoadMesh(reader);
        Vertices = vertices;
        VertexIndices = vertexIndices;
        TextureIndices = [new UvMap { Channel = PrimaryChannelIndex, TextureIndices = textureIndices }];
        Normals = Array.Empty<Vector3>(); // Normals are optional, loaded below if stream contains them.
        MaterialIndices = materialIndices;

        TextureCoordinates = ReadTextureCoordinates(reader);

        // Loop any remaining data. First 4 bytes per segment are a descriptor.
        while (stream.Position < stream.Length)
        {
            char[] descriptorCharacters = reader.ReadChars(4);
            if (descriptorCharacters.Length != 4)
            {
                throw new EndOfStreamException("Unable to read the complete mesh data descriptor.");
            }

            Enum.TryParse(new string(descriptorCharacters), true, out MeshDataDescriptor descriptor);
            switch (descriptor)
            {
                case MeshDataDescriptor.TMAP:
                    TextureIndices =
                    [
                        .. TextureIndices,
                        .. ReadUvMaps(reader, VertexIndices.Count)
                    ];
                    break;

                case MeshDataDescriptor.NORM:
                    Normals = ReadNormals(reader, Vertices.Count);
                    break;

                default:
                    throw new SilentHunterParserException($"Unexpected descriptor '{descriptor}'.");
            }
        }

        return Task.CompletedTask;
    }

    private static (Vector3[] Vertices, ushort[] VertexIndices, ushort[] TextureIndices, byte[] MaterialIndices) LoadMesh(BinaryReader reader)
    {
        // Read vertices.
        int vertexCount = reader.ReadInt32();
        var vertices = new Vector3[vertexCount];
        for (int i = 0; i < vertices.Length; i++)
        {
            vertices[i] = reader.ReadStruct<Vector3>();
        }

        // Read faces, texture indices and material index.
        int faceCount = reader.ReadInt32();
        int vertexIndexCount = faceCount * 3;
        ushort[] vertexIndices = new ushort[vertexIndexCount];
        ushort[] textureIndices = new ushort[vertexIndexCount];
        byte[] materialIndices = new byte[faceCount];
        for (int faceIndex = 0, vertexIndex = 0; faceIndex < faceCount; faceIndex++, vertexIndex += 3)
        {
            vertexIndices[vertexIndex] = reader.ReadUInt16();
            vertexIndices[vertexIndex + 1] = reader.ReadUInt16();
            vertexIndices[vertexIndex + 2] = reader.ReadUInt16();
            textureIndices[vertexIndex] = reader.ReadUInt16();
            textureIndices[vertexIndex + 1] = reader.ReadUInt16();
            textureIndices[vertexIndex + 2] = reader.ReadUInt16();
            materialIndices[faceIndex] = reader.ReadByte();
        }

        return (vertices, vertexIndices, textureIndices, materialIndices);
    }

    private static Vector2[] ReadTextureCoordinates(BinaryReader reader)
    {
        // Read texture coordinates.
        var textureCoordinates = new Vector2[reader.ReadInt32()];
        for (int i = 0; i < textureCoordinates.Length; i++)
        {
            textureCoordinates[i] = reader.ReadStruct<Vector2>();
        }

        return textureCoordinates;
    }

    private static UvMap[] ReadUvMaps(BinaryReader reader, int vertexCount)
    {
        byte mapCount = reader.ReadByte();

        var uvMaps = new UvMap[mapCount];
        for (int i = 0; i < uvMaps.Length; i++)
        {
            byte channel = reader.ReadByte();
            ushort[] textureIndices = new ushort[vertexCount];
            for (int j = 0; j < textureIndices.Length; j++)
            {
                textureIndices[j] = reader.ReadUInt16();
            }

            uvMaps[i] = new UvMap
            {
                Channel = channel,
                TextureIndices = textureIndices
            };
        }

        return uvMaps;
    }

    private static Vector3[] ReadNormals(BinaryReader reader, int vertexCount)
    {
        var normals = new Vector3[vertexCount];
        for (int i = 0; i < normals.Length; i++)
        {
            normals[i] = reader.ReadStruct<Vector3>();
        }

        return normals;
    }


    /// <inheritdoc />
    protected override Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var writer = new BinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        writer.Write(Id);

        writer.WriteStruct(Type);

        // Pick the primary map to write with the mesh. If no map exists for the primary channel, use the first map.
        int primaryMapIndex = TextureIndices.IndexOf(map => map.Channel == PrimaryChannelIndex);
        primaryMapIndex = primaryMapIndex < 0 ? 0: primaryMapIndex;
        UvMap uvMap = TextureIndices[primaryMapIndex];

        WriteMesh(writer, Vertices, VertexIndices, uvMap.TextureIndices ?? Array.Empty<ushort>(), MaterialIndices);

        WriteTextureCoordinates(writer, TextureCoordinates);

        WriteUvMaps(writer, TextureIndices, primaryMapIndex);

        WriteNormals(writer, Normals);
        return Task.CompletedTask;
    }

    private static void WriteMesh
    (
        BinaryWriter writer,
        ICollection<Vector3> vertices,
        IList<ushort> vertexIndices,
        IList<ushort> textureIndices,
        IList<byte> materialIndices)
    {
        writer.Write(vertices.Count);
        foreach (Vector3 vector in vertices)
        {
            writer.WriteStruct(vector);
        }

        int faceCount = vertexIndices.Count / 3;
        writer.Write(faceCount);

        for (int i = 0; i < vertexIndices.Count; i += 3)
        {
            writer.Write(vertexIndices[i]);
            writer.Write(vertexIndices[i + 1]);
            writer.Write(vertexIndices[i + 2]);
            writer.Write(textureIndices[i]);
            writer.Write(textureIndices[i + 1]);
            writer.Write(textureIndices[i + 2]);
            writer.Write(materialIndices[i / 3]);
        }
    }

    private static void WriteTextureCoordinates(BinaryWriter writer, ICollection<Vector2> textureCoordinates)
    {
        writer.Write(textureCoordinates.Count);
        foreach (Vector2 texV in textureCoordinates)
        {
            writer.WriteStruct(texV);
        }
    }

    private static void WriteUvMaps(BinaryWriter writer, IList<UvMap> textureIndices, int primaryMapIndex)
    {
        if (textureIndices is not { Count: > 1 })
        {
            return;
        }

        writer.Write(nameof(MeshDataDescriptor.TMAP), false);

        // Write number of channels.
        writer.Write((byte)(textureIndices.Count - 1));

        // Write indices for all channels except the one saved with SaveMesh.
        for (int i = 0; i < textureIndices.Count; i++)
        {
            if (i == primaryMapIndex)
            {
                continue;
            }

            UvMap uvMap = textureIndices[i];

            // Write map channel index.
            writer.Write(uvMap.Channel);
            foreach (ushort index in uvMap.TextureIndices)
            {
                writer.Write(index);
            }
        }
    }

    private static void WriteNormals(BinaryWriter writer, ICollection<Vector3> normals)
    {
        if (normals is not { Count: > 0 })
        {
            return;
        }

        writer.Write(nameof(MeshDataDescriptor.NORM), false);
        foreach (Vector3 normal in normals)
        {
            writer.WriteStruct(normal);
        }
    }
}
