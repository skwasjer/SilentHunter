using System.Diagnostics;
using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Dat.Chunks;

/// <summary>
/// Represents the label chunk.
/// </summary>
[DebuggerDisplay("{ToString(),nq}: {Text}")]
public sealed class LabelChunk : DatChunk
{
    private string _text;

    /// <summary>
    /// Initializes a new instance of the <see cref="LabelChunk" /> class.
    /// </summary>
    public LabelChunk()
        : base(DatFile.Magics.Label)
    {
    }

    /// <inheritdoc />
    public override bool SupportsParentId { get => true; }

    /// <summary>
    /// Gets or sets the label text.
    /// </summary>
    public string Text
    {
        get => _text ?? string.Empty;
        set => _text = value;
    }

    /// <inheritdoc />
    protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        // Read the parent id.
        ParentId = await reader.ReadUInt64Async(cancellationToken).ConfigureAwait(false);

        // The rest of the stream holds the name + terminating zero.
        if (stream.Length > stream.Position)
        {
            Text = await reader.ReadNullTerminatedStringAsync(cancellationToken).ConfigureAwait(false);
        }

        // Some files contain more data, problem seen mainly in some mods due to hex editing likely. Chunk will be correctly serialized upon next save.
        if (stream.Length > stream.Position)
        {
            stream.Position = stream.Length;
        }

    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        // Write the parent id.
        await writer.WriteUInt64Async(ParentId, cancellationToken).ConfigureAwait(false);

        // Write name + terminating zero.
        await writer.WriteNullTerminatedStringAsync(Text, cancellationToken).ConfigureAwait(false);
    }
}
