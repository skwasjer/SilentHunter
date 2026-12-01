using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Dat.Chunks;

/// <summary>
/// </summary>
/// <remarks>
/// Probably poorly named.
/// </remarks>
public sealed class BodyPartsChunk : DatChunk
{
    /// <summary>
    /// Initializes a new instance of the <see cref="BodyPartsChunk" /> class.
    /// </summary>
    public BodyPartsChunk()
        : base(DatFile.Magics.BodyParts)
    {
        Parts = new List<string>();
    }

    /// <inheritdoc />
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
    /// Gets the part names.
    /// </summary>
    public List<string> Parts { get; }

    /// <summary>
    /// Gets whether the chunk supports an id field.
    /// </summary>
    public override bool SupportsId { get => true; }

    /// <inheritdoc />
    protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        Id = await reader.ReadUInt32Async(cancellationToken).ConfigureAwait(false); // Read an id as an uint.

        Parts.Clear();

        int partCount = await reader.ReadInt32Async(cancellationToken).ConfigureAwait(false);
        for (int i = 0; i < partCount; i++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            Parts.Add(await reader.ReadNullTerminatedStringAsync(cancellationToken).ConfigureAwait(false));
        }
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        await writer.WriteUInt32Async((uint)Id, cancellationToken).ConfigureAwait(false); // Write an id as an uint.

        await writer.WriteInt32Async(Parts.Count, cancellationToken).ConfigureAwait(false);
        foreach (string partName in Parts)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteNullTerminatedStringAsync(partName, cancellationToken).ConfigureAwait(false);
        }
    }
}
