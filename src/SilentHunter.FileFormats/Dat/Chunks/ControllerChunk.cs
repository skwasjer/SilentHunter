using System.Diagnostics;
using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Dat.Chunks;

/// <summary>
/// Represents a controller identifier class.
/// </summary>
[DebuggerDisplay("{ToString(),nq}: {Name}")]
public sealed class ControllerChunk : DatChunk
{
    /// <summary>
    /// Initializes a new instance of the <see cref="ControllerChunk" /> class.
    /// </summary>
    public ControllerChunk()
        : base(DatFile.Magics.Controller)
    {
    }

    /// <summary>
    /// Gets or sets the controller name.
    /// </summary>
    public string Name { get; set; }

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

        // Read id and parent id.
        Id = await reader.ReadUInt64Async(cancellationToken).ConfigureAwait(false);
        ParentId = await reader.ReadUInt64Async(cancellationToken).ConfigureAwait(false);

        // Skip byte.
        byte alwaysZero = await reader.ReadByteAsync(cancellationToken).ConfigureAwait(false);
        Debug.Assert(alwaysZero == byte.MinValue, "Controllers: expecting byte=0.");

        // The rest of the stream holds the name + terminating zero.
        if (stream.Length > stream.Position)
        {
            Name = await reader.ReadNullTerminatedStringAsync(cancellationToken).ConfigureAwait(false);

            // Some files contain more data, problem seen mainly in some mods due to hex editing likely. Chunk will be correctly serialized upon next save.
            if (stream.Length > stream.Position)
            {
                stream.Position = stream.Length;
            }
        }
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        // Write id and parent id.
        await writer.WriteUInt64Async(Id, cancellationToken).ConfigureAwait(false);
        await writer.WriteUInt64Async(ParentId, cancellationToken).ConfigureAwait(false);

        // Zero byte.
        await writer.WriteByteAsync(byte.MinValue, cancellationToken).ConfigureAwait(false);

        // Write name + terminating zero.
        if (Name is not null)
        {
            await writer.WriteNullTerminatedStringAsync(Name, cancellationToken).ConfigureAwait(false);
        }
    }
}
