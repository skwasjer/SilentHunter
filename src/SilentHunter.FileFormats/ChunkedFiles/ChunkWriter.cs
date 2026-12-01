using System.Text;
using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.ChunkedFiles;

/// <summary>
/// Represents a writer with which <see cref="IChunk" />'s can be written to a stream.
/// </summary>
/// <typeparam name="TMagic">The type of the magic.</typeparam>
/// <typeparam name="TChunk">The type of the chunk.</typeparam>
public class ChunkWriter<TMagic, TChunk> : IDisposable
    where TMagic : struct
    where TChunk : IChunk
{
    private AsyncBinaryWriter _writer;

    /// <summary>
    /// Initializes a new instance of <see cref="ChunkWriter{TMagic,TChunk}" />.
    /// </summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="leaveOpen">True to leave the stream open.</param>
    public ChunkWriter(Stream stream, bool leaveOpen)
    {
        if (stream == null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        _writer = new AsyncBinaryWriter(stream, Encoding.Default, leaveOpen);
    }

    /// <summary>
    /// Clean up any remaining resources.
    /// </summary>
    ~ChunkWriter()
    {
        Dispose(false);
    }

    /// <summary>
    /// Release managed and unmanaged resources.
    /// </summary>
    /// <param name="disposing">True if disposing.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (IsDisposed)
        {
            return;
        }

        if (disposing)
        {
            // Dispose managed.
            _writer?.Dispose();
            _writer = null;
        }
        // Dispose unmanaged.

        IsDisposed = true;
    }

    /// <summary>
    /// Releases all resources associated with this <see cref="ChunkWriter{TMagic,TChunk}" /> object.
    /// </summary>
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }

    /// <summary>
    /// Gets whether the object is disposed.
    /// </summary>
    protected bool IsDisposed
    {
        get;
        private set;
    }

    /// <summary>
    /// Gets the underlying stream.
    /// </summary>
    public virtual Stream BaseStream { get => _writer.BaseStream; }

    /// <summary>
    /// Writes the magic to the stream asynchronously.
    /// </summary>
    /// <param name="magic">The magic.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public virtual async Task WriteMagicAsync(TMagic magic, CancellationToken cancellationToken = default)
    {
        if (IsDisposed)
        {
            throw new ObjectDisposedException(GetType().Name);
        }

        cancellationToken.ThrowIfCancellationRequested();
        await _writer.WriteStructAsync(magic, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes the specified <paramref name="chunk" /> to the stream.
    /// </summary>
    /// <param name="chunk">The chunk to write to the stream.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public virtual async Task WriteAsync(TChunk chunk, CancellationToken cancellationToken = default)
    {
        if (IsDisposed)
        {
            throw new ObjectDisposedException(GetType().Name);
        }

        cancellationToken.ThrowIfCancellationRequested();

        chunk.FileOffset = BaseStream.Position;
        await WriteMagicAsync((TMagic)chunk.Magic, cancellationToken).ConfigureAwait(false);
        await chunk.SerializeAsync(BaseStream, cancellationToken).ConfigureAwait(false);
    }
}
