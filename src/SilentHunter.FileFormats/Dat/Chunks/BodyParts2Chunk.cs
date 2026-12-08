#nullable enable
#if DEBUG

namespace SilentHunter.FileFormats.Dat.Chunks;

/// <summary>
/// </summary>
public sealed class BodyParts2Chunk : DatChunk
{
    /// <summary>
    /// </summary>
    public BodyParts2Chunk()
        : base(DatFile.Magics.BodyParts2)
    {
    }

    /// <summary>
    /// Gets or sets the part id.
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
    /// Gets or sets the part its parent id.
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

        using (var reader = new BinaryReader(stream, FileEncoding.Default, leaveOpen: true))
        {
            Id = reader.ReadUInt32(); // Read an id as an uint.
            ParentId = reader.ReadUInt32(); // Read an id as an uint.
        }

        return base.DeserializeAsync(stream, cancellationToken);
    }

    /// <inheritdoc />
    protected override Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using (var writer = new BinaryWriter(stream, FileEncoding.Default, leaveOpen: true))
        {
            writer.Write((uint)Id);
            writer.Write((uint)ParentId);
        }

        return base.SerializeAsync(stream, cancellationToken);
    }
}
#endif
