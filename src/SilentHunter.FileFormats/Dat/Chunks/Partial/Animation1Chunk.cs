using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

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
    protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        Id = await reader.ReadUInt32Async(cancellationToken).ConfigureAwait(false);
        // Read the parent id.
        ParentId = await reader.ReadUInt32Async(cancellationToken).ConfigureAwait(false);

        // The rest of the stream holds the name + terminating zero.
        if (stream.Length > stream.Position)
        {
            Name = await reader.ReadNullTerminatedStringAsync(cancellationToken).ConfigureAwait(false);
        }

        // Make sure we are at end of stream.
        //if (stream.Length > stream.Position)
        //	stream.Position = stream.Length;
        //Debug.WriteLine(_texture);
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        // Write the parent id.
        await writer.WriteUInt64Async(ParentId, cancellationToken).ConfigureAwait(false);

        // Write name + terminating zero.
        if (!string.IsNullOrEmpty(Name))
        {
            await writer.WriteNullTerminatedStringAsync(Name, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            await writer.WriteByteAsync(byte.MinValue, cancellationToken).ConfigureAwait(false);
        }
    }

    /// <inheritdoc />
    public override string ToString()
    {
        return base.ToString() + ": " + Name;
    }
}
#endif
