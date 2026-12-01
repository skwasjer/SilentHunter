#nullable enable
using System.Buffers.Binary;
using System.Text;

namespace SilentHunter.FileFormats.IO;

internal sealed class AsyncBinaryWriter(Stream output, Encoding? encoding = null, bool leaveOpen = true)
    : BinaryWriter(output, encoding ?? Encoding.UTF8, leaveOpen)
{
    private readonly Stream _stream = output;
    private readonly byte[] _buffer = new byte[8];

    public ValueTask WriteSByteAsync(sbyte value, CancellationToken cancellationToken = default)
    {
        _buffer[0] = unchecked((byte)value);
        return WriteBufferAsync(1, cancellationToken);
    }

    public ValueTask WriteByteAsync(byte value, CancellationToken cancellationToken = default)
    {
        _buffer[0] = value;
        return WriteBufferAsync(1, cancellationToken);
    }

    public ValueTask WriteInt16Async(short value, CancellationToken cancellationToken = default)
    {
        BinaryPrimitives.WriteInt16LittleEndian(_buffer, value);
        return WriteBufferAsync(2, cancellationToken);
    }

    public ValueTask WriteUInt16Async(ushort value, CancellationToken cancellationToken = default)
    {
        BinaryPrimitives.WriteUInt16LittleEndian(_buffer, value);
        return WriteBufferAsync(2, cancellationToken);
    }

    public ValueTask WriteInt32Async(int value, CancellationToken cancellationToken = default)
    {
        BinaryPrimitives.WriteInt32LittleEndian(_buffer, value);
        return WriteBufferAsync(4, cancellationToken);
    }

    public ValueTask WriteUInt32Async(uint value, CancellationToken cancellationToken = default)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(_buffer, value);
        return WriteBufferAsync(4, cancellationToken);
    }

    public ValueTask WriteInt64Async(long value, CancellationToken cancellationToken = default)
    {
        BinaryPrimitives.WriteInt64LittleEndian(_buffer, value);
        return WriteBufferAsync(8, cancellationToken);
    }

    public ValueTask WriteUInt64Async(ulong value, CancellationToken cancellationToken = default)
    {
        BinaryPrimitives.WriteUInt64LittleEndian(_buffer, value);
        return WriteBufferAsync(8, cancellationToken);
    }

    public ValueTask WriteSingleAsync(float value, CancellationToken cancellationToken = default)
    {
        Buffer.BlockCopy(BitConverter.GetBytes(value), 0, _buffer, 0, sizeof(float));
        if (!BitConverter.IsLittleEndian)
        {
            Array.Reverse(_buffer, 0, sizeof(float));
        }

        return WriteBufferAsync(sizeof(float), cancellationToken);
    }

    public ValueTask WriteDoubleAsync(double value, CancellationToken cancellationToken = default)
    {
        Buffer.BlockCopy(BitConverter.GetBytes(value), 0, _buffer, 0, sizeof(double));
        if (!BitConverter.IsLittleEndian)
        {
            Array.Reverse(_buffer, 0, sizeof(double));
        }

        return WriteBufferAsync(sizeof(double), cancellationToken);
    }

    public ValueTask WriteBooleanAsync(bool value, CancellationToken cancellationToken = default)
    {
        _buffer[0] = value ? (byte)1 : (byte)0;
        return WriteBufferAsync(1, cancellationToken);
    }

    public ValueTask WriteStringAsync(string value, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Sync writing due to complexity of decoding.
        Write(value);
        return default;
    }

    public ValueTask WriteCharAsync(char value, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Sync writing due to complexity of decoding.
        Write(value);
        return default;
    }

    public ValueTask WriteCharsAsync(char[] chars, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Sync writing due to complexity of decoding.
        Write(chars);
        return default;
    }

    public ValueTask WriteBytesAsync(byte[] buffer, CancellationToken cancellationToken = default)
    {
        if (buffer is null)
        {
            throw new ArgumentNullException(nameof(buffer));
        }

        return WriteBytesAsync(buffer, 0, buffer.Length, cancellationToken);
    }

    public ValueTask WriteBytesAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken = default)
    {
        if (buffer is null)
        {
            throw new ArgumentNullException(nameof(buffer));
        }

        if (offset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset));
        }

        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        if (buffer.Length - offset < count)
        {
            throw new ArgumentException("Offset and count exceed the buffer bounds.");
        }

        cancellationToken.ThrowIfCancellationRequested();
        return new ValueTask(_stream.WriteAsync(buffer, offset, count, cancellationToken));
    }

    private async ValueTask WriteBufferAsync(int count, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        await _stream.WriteAsync(_buffer, 0, count, cancellationToken).ConfigureAwait(false);
    }
}
