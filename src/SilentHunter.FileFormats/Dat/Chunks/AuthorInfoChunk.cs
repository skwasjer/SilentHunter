using System.Diagnostics;
using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Dat.Chunks;

/// <summary>
/// Represents the AuthorInfo chunk of a Silent Hunter game file.
/// </summary>
[DebuggerDisplay("{ToString(),nq}: {Author}, Description = {Description}")]
public sealed class AuthorInfoChunk : DatChunk
{
    private string _author;

    /// <summary>
    /// Initializes a new instance of the <see cref="AuthorInfoChunk" /> class.
    /// </summary>
    public AuthorInfoChunk()
        : base(DatFile.Magics.AuthorInfo)
    {
    }

    /// <summary>
    /// Gets or sets an unknown <see cref="long" /> value.
    /// </summary>
    public long Unknown { get; set; }

    /// <summary>
    /// Gets or sets the author that created or last modified the file.
    /// </summary>
    public string Author
    {
        get => _author ?? string.Empty;
        set => _author = value;
    }

    /// <summary>
    /// Gets or sets the description of the file. In case this is an original, unmodified file, this property will most likely hold the value "Created/modified with Kashmir".
    /// </summary>
    public string Description { get; set; }

    /// <inheritdoc />
    protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        Unknown = await ReadUnknownDataAsync(reader, (r, ct) => r.ReadInt64Async(ct), "No idea", cancellationToken).ConfigureAwait(false);

        Author = await reader.ReadNullTerminatedStringAsync(cancellationToken).ConfigureAwait(false);
        Description = stream.Position < stream.Length
            ? await reader.ReadNullTerminatedStringAsync(cancellationToken).ConfigureAwait(false)
            : null;

        if (stream.Position == stream.Length)
        {
            return;
        }

        // S3D adds a signature. Ignore.
        string s3dSignature = (await reader.ReadStringAsync((int)(stream.Length - stream.Position - 1), cancellationToken).ConfigureAwait(false))?.TrimEnd(" \0".ToCharArray());
        Debug.WriteLine(s3dSignature);
        if (stream.Length > stream.Position)
        {
            stream.Position = stream.Length;
        }
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        await writer.WriteStructAsync(Unknown, cancellationToken).ConfigureAwait(false);

        await writer.WriteNullTerminatedStringAsync(Author, cancellationToken).ConfigureAwait(false);
        if (Description is not null)
        {
            await writer.WriteNullTerminatedStringAsync(Description, cancellationToken).ConfigureAwait(false);
        }
    }
}
