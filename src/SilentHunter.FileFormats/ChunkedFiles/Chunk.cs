#nullable enable
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.ChunkedFiles;

/// <summary>
/// Represents a file chunk, which is identified via a strongly typed magic.
/// </summary>
/// <typeparam name="TMagic">The type of the magic.</typeparam>
public abstract class Chunk<TMagic> : IChunk<TMagic>
{
    private long _size;

    /// <summary>
    /// Initializes a new instance of <see cref="Chunk{TMagic}" />.
    /// </summary>
    /// <param name="magic">The magic for this chunk.</param>
    protected Chunk(TMagic magic)
    {
        Magic = magic;
    }

    /// <inheritdoc />
    Task IRawSerializable.DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        return DeserializeAsync(stream, cancellationToken);
    }

    /// <inheritdoc />
    Task IRawSerializable.SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        return SerializeAsync(stream, cancellationToken);
    }

    /// <summary>
    /// Gets or sets the magic.
    /// </summary>
    object IChunk.Magic
    {
        get => Magic ?? throw new InvalidOperationException("Magic is null.");
        set => Magic = (TMagic)value;
    }

    /// <summary>
    /// Gets or sets the magic.
    /// </summary>
    public TMagic Magic { get; set; }

    long IChunk.Size
    {
        get => _size;
        set => _size = value;
    }

    /// <summary>
    /// Gets the size of the chunk.
    /// </summary>
    public virtual long Size { get => _size; }

    /// <summary>
    /// Gets or sets the file offset.
    /// </summary>
    public long FileOffset { get; set; }

    /// <summary>
    /// Gets or sets the parent file.
    /// </summary>
    public IChunkFile? ParentFile { get; set; }

    /// <summary>
    /// Returns a string that represents the current object.
    /// </summary>
    /// <returns>
    /// A string that represents the current object.
    /// </returns>
    public override string ToString()
    {
        return $"{GetType().Name}: magic={Magic}, size={Size}";
    }

    /// <summary>
    /// Gets array of raw chunk bytes. This array is only filled if inheritors did not fully implement deserialization.
    /// </summary>
    public byte[] Bytes
    {
        get;
        private set;
    } = [];

    /// <summary>
    /// Deserializes the implemented class from specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    protected virtual Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        _size = stream.Length - stream.Position;
        if (_size == 0)
        {
            Bytes = [];
            return Task.CompletedTask;
        }

        byte[] buffer = new byte[_size];
        Bytes = buffer;
        return stream.ReadExactlyAsync(buffer, (int)_size, cancellationToken).AsTask();
    }

    /// <summary>
    /// Serializes the implemented class to specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    protected virtual Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (Bytes.Length == 0)
        {
            return Task.CompletedTask;
        }

        return stream.WriteAsync(Bytes, 0, Bytes.Length, cancellationToken);
    }
}
