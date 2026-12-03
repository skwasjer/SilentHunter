using SilentHunter.FileFormats.Extensions;

namespace SilentHunter.FileFormats.Dat.Chunks.Partial;
#if DEBUG
/// <summary>
/// </summary>
/// <remarks>
/// Largely unknown chunk (not released).
/// </remarks>
public sealed class Animation1Chunk : DatChunk
{
    /// <summary>
    /// </summary>
    public Animation1Chunk()
        : base(DatFile.Magics.Animation1)
    {
    }

    /// <summary>
    /// Gets or sets the name.
    /// </summary>
    public string Name { get; set; }

    /// <summary>
    /// Gets or sets the chunk id.
    /// </summary>
    public override ulong Id
    {
        get => base.Id;
        set
        {
            if (value > uint.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "The id for this chunk is only 4 bytes in length (UInt32).");
            }

            base.Id = value;
        }
    }

    /// <summary>
    /// Gets or sets the chunk its parent id.
    /// </summary>
    public override ulong ParentId
    {
        get => base.ParentId;
        set
        {
            if (value > uint.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(value), "The parent id for this chunk is only 4 bytes in length (UInt32).");
            }

            base.ParentId = value;
        }
    }

    /// <summary>
    /// Gets whether the chunk supports an id field.
    /// </summary>
    public override bool SupportsId { get => true; }

    /// <summary>
    /// Gets whether the chunk supports a parent id field.
    /// </summary>
    public override bool SupportsParentId { get => true; }

    /// <inheritdoc />
    protected override Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var reader = new BinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        // Read the id and parent id.
        Id = reader.ReadUInt32();
        ParentId = reader.ReadUInt32();

        // The rest of the stream holds the name + terminating zero.
        if (stream.Length > stream.Position)
        {
            Name = reader.ReadNullTerminatedString();
        }

        // Make sure we are at end of stream.
        //if (stream.Length > stream.Position)
        //	stream.Position = stream.Length;
        //Debug.WriteLine(_texture);
        return Task.CompletedTask;
    }

    /// <inheritdoc />
    protected override Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var writer = new BinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        // Write the id and parent id.
        writer.Write((uint)Id);
        writer.Write((uint)ParentId);

        // Write name + terminating zero.
        if (!string.IsNullOrEmpty(Name))
        {
            writer.WriteNullTerminatedString(Name);
        }
        else
        {
            writer.Write(byte.MinValue);
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return base.ToString() + ": " + Name;
    }
}
#endif
