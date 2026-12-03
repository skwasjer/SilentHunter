using SilentHunter.FileFormats.Extensions;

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
    protected override Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var reader = new BinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        Id = reader.ReadUInt32(); // Read an id as an uint.

        Parts.Clear();

        int partCount = reader.ReadInt32();
        for (int i = 0; i < partCount; i++)
        {
            Parts.Add(reader.ReadNullTerminatedString());
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    protected override Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var writer = new BinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        writer.Write((uint)Id); // Write an id as an uint.

        writer.Write(Parts.Count);
        foreach (string partName in Parts)
        {
            writer.WriteNullTerminatedString(partName);
        }

        return Task.CompletedTask;
    }
}
