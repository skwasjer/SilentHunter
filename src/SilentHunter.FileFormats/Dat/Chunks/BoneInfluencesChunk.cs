using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Dat.Chunks;

/// <summary>
/// </summary>
/// <remarks>
/// Probably poorly named.
/// </remarks>
public sealed class BoneInfluencesChunk : DatChunk
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BoneInfluencesChunk" /> class.
    /// </summary>
    public BoneInfluencesChunk()
        : base(DatFile.Magics.BoneInfluences)
    {
        WeightsAndIndices = new List<BoneInfluence>();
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

    /// <summary>
    /// </summary>
    public List<BoneInfluence> WeightsAndIndices { get; }

    /// <inheritdoc />
    protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        Id = await reader.ReadUInt32Async(cancellationToken).ConfigureAwait(false); // Read an id as an uint.
        ParentId = await reader.ReadUInt32Async(cancellationToken).ConfigureAwait(false); // Read an id as an uint.

        WeightsAndIndices.Clear();

        int count = await reader.ReadInt32Async(cancellationToken).ConfigureAwait(false);
        for (int i = 0; i < count; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            WeightsAndIndices.Add(await reader.ReadStructAsync<BoneInfluence>(cancellationToken).ConfigureAwait(false));
        }
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        await writer.WriteUInt32Async((uint)Id, cancellationToken).ConfigureAwait(false);
        await writer.WriteUInt32Async((uint)ParentId, cancellationToken).ConfigureAwait(false);

        await writer.WriteInt32Async(WeightsAndIndices.Count, cancellationToken).ConfigureAwait(false);
        foreach (BoneInfluence wi in WeightsAndIndices)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteStructAsync(wi, cancellationToken).ConfigureAwait(false);
        }
    }
}
