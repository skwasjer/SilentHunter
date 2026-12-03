using System.Diagnostics;
using SilentHunter.FileFormats.Extensions;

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
    protected override Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var reader = new BinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        // Read the parent id.
        ParentId = reader.ReadUInt64();

        // The rest of the stream holds the name + terminating zero.
        Text = null;
        if (stream.Length > stream.Position)
        {
            Text = reader.ReadNullTerminatedString();
        }

        // Some files contain more data, problem seen mainly in some mods due to hex editing likely. Chunk will be correctly serialized upon next save.
        if (stream.Length > stream.Position)
        {
            stream.Position = stream.Length;
        }

        return Task.CompletedTask;
    }

    /// <inheritdoc />
    protected override Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        using var writer = new BinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        // Write the parent id.
        writer.Write(ParentId);

        // Write name + terminating zero.
        writer.WriteNullTerminatedString(Text);

        return Task.CompletedTask;
    }
}
