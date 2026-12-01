using System.Diagnostics;
using System.Runtime.InteropServices;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Dat.Chunks;

/// <summary>
/// Represents the index chunk, which stores chunk ids with their absolute file position.
/// </summary>
[DebuggerDisplay("{ToString(),nq}: {Entries.Count} entries")]
public sealed class IndexChunk : DatChunk
{
    /// <summary>
    /// Represents a file index of a chunk.
    /// </summary>
    [DebuggerDisplay("Id = {Id,nq}, FileOffset = {FileOffset,nq}")]
    [StructLayout(LayoutKind.Sequential, Pack = 4)]
    public struct Entry
    {
        /// <summary>
        /// The chunk id.
        /// </summary>
        public ulong Id;

        /// <summary>
        /// The file offset at which the chunk is located.
        /// </summary>
        public int FileOffset;

        /// <summary>
        /// The size of this structure.
        /// </summary>
        internal static readonly int Size = Marshal.SizeOf(typeof(Entry));
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="IndexChunk" /> class.
    /// </summary>
    public IndexChunk()
        : base(DatFile.Magics.Index)
    {
    }

    /// <summary>
    /// Gets a list of index entries.
    /// </summary>
    public IList<Entry> Entries { get; set; } = new List<Entry>();

    /// <summary>
    /// Rebuilds the index by enumerating all chunks in the parent file.
    /// </summary>
    public void Rebuild()
    {
        if (ParentFile != null)
        {
            Entries = ParentFile.Chunks
                .Cast<DatChunk>()
                .Where(chunk => chunk.SupportsId)
                .Select(chunk => new Entry { Id = chunk.Id, FileOffset = (int)chunk.FileOffset })
                .ToList();
        }
    }

    /// <inheritdoc />
    protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using (var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true))
        {
            var entries = new List<Entry>();

            int indexItems = (int)(stream.Length - stream.Position) / Entry.Size;
            for (int i = 0; i < indexItems; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();
                entries.Add(new Entry
                {
                    Id = await reader.ReadUInt64Async(cancellationToken).ConfigureAwait(false),
                    FileOffset = await reader.ReadInt32Async(cancellationToken).ConfigureAwait(false),
                });
            }

            Entries = entries;
        }

        // Sometimes some extra invalid data (not divisible by 12) is here, problem seen mainly in some mods due to hex editing likely. Chunk will be correctly serialized upon next save.
        if (stream.Length > stream.Position)
        {
            stream.Position = stream.Length;
        }

    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Rebuild();

        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        foreach (Entry entry in Entries)
        {
            cancellationToken.ThrowIfCancellationRequested();
            await writer.WriteUInt64Async(entry.Id, cancellationToken).ConfigureAwait(false);
            await writer.WriteInt32Async(entry.FileOffset, cancellationToken).ConfigureAwait(false);
        }
    }
}
