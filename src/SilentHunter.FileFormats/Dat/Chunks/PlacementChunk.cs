using System.Numerics;
using SilentHunter.FileFormats.IO;
using SilentHunter.FileFormats.Extensions;

namespace SilentHunter.FileFormats.Dat.Chunks;

/// <summary>
/// </summary>
/// <remarks>
/// The type name is somewhat poor choice.
/// </remarks>
public sealed class PlacementChunk : DatChunk
{
    /// <summary>
    /// Initializes a new instance of the <see cref="PlacementChunk" />.
    /// </summary>
    public PlacementChunk()
        : base(DatFile.Magics.Placement)
    {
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
    /// Gets or sets the world offset.
    /// </summary>
    public Vector3 Offset { get; set; }

    /// <summary>
    /// Gets or sets the rotation (or well, I think it is rotation).
    /// </summary>
    public Vector3 Rotation { get; set; }

    /// <summary>
    /// Gets or sets the id of the node that this chunk defines placement for. This is usually an id in an external dat-file/library.
    /// </summary>
    public ulong NodeId { get; set; }

    /// <inheritdoc />
    protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        Id = await reader.ReadUInt64Async(cancellationToken).ConfigureAwait(false);
        ParentId = await reader.ReadUInt64Async(cancellationToken).ConfigureAwait(false);

        NodeId = await reader.ReadUInt64Async(cancellationToken).ConfigureAwait(false);

        Offset = await reader.ReadStructAsync<Vector3>(cancellationToken).ConfigureAwait(false);
        Rotation = await reader.ReadStructAsync<Vector3>(cancellationToken).ConfigureAwait(false);
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        await writer.WriteUInt64Async(Id, cancellationToken).ConfigureAwait(false);
        await writer.WriteUInt64Async(ParentId, cancellationToken).ConfigureAwait(false);

        await writer.WriteUInt64Async(NodeId, cancellationToken).ConfigureAwait(false);

        await writer.WriteStructAsync(Offset, cancellationToken).ConfigureAwait(false);
        await writer.WriteStructAsync(Rotation, cancellationToken).ConfigureAwait(false);
    }
}
