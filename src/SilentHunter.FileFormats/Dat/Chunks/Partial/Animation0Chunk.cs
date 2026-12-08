#nullable enable
namespace SilentHunter.FileFormats.Dat.Chunks.Partial;
#if DEBUG
/// <summary>
/// </summary>
/// <remarks>
/// Largely unknown chunk (not released).
/// </remarks>
public sealed class Animation0Chunk : DatChunk
{
    /// <summary>
    /// </summary>
    public Animation0Chunk()
        : base(DatFile.Magics.Animation0)
    {
    }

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
