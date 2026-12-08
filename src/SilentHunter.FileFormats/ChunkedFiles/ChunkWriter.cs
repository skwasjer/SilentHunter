#nullable enable
using System.Text;
using SilentHunter.FileFormats.Extensions;

namespace SilentHunter.FileFormats.ChunkedFiles;

/// <summary>
/// Represents a writer with which <see cref="IChunk" />'s can be written to a stream.
/// </summary>
/// <typeparam name="TMagic">The type of the magic.</typeparam>
/// <typeparam name="TChunk">The type of the chunk.</typeparam>
public sealed class ChunkWriter<TMagic, TChunk> : IDisposable
    where TMagic : struct
    where TChunk : IChunk
{
    private readonly BinaryWriter _writer;
    private bool _disposed;

    /// <summary>
    /// Initializes a new instance of <see cref="ChunkWriter{TMagic,TChunk}" />.
    /// </summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="leaveOpen">True to leave the stream open.</param>
    public ChunkWriter(Stream stream, bool leaveOpen)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        _writer = new BinaryWriter(stream, Encoding.Default, leaveOpen);
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        _writer.Dispose();
    }

    /// <summary>
    /// Gets the underlying stream.
    /// </summary>
    public Stream BaseStream { get => _writer.BaseStream; }


    /// <summary>
    /// Writes the magic to the stream asynchronously.
    /// </summary>
    /// <param name="magic">The magic.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task WriteMagicAsync(TMagic magic, CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            return Task.FromException(new ObjectDisposedException(GetType().Name));
        }

        if (cancellationToken.IsCancellationRequested)
        {
            return Task.FromCanceled(cancellationToken);
        }

        try
        {
            _writer.WriteStruct(magic);
            return Task.CompletedTask;
        }
        catch (Exception ex)
        {
            return Task.FromException(ex);
        }
    }

    /// <summary>
    /// Writes the specified <paramref name="chunk" /> to the stream.
    /// </summary>
    /// <param name="chunk">The chunk to write to the stream.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public async Task WriteAsync(TChunk chunk, CancellationToken cancellationToken = default)
    {
        if (_disposed)
        {
            throw new ObjectDisposedException(GetType().Name);
        }

        cancellationToken.ThrowIfCancellationRequested();

        chunk.FileOffset = BaseStream.Position;
        _writer.WriteStruct((TMagic)chunk.Magic);
        await chunk.SerializeAsync(BaseStream, cancellationToken).ConfigureAwait(false);
    }
}
