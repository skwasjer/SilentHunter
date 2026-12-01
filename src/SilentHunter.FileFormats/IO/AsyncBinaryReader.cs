#nullable enable
using System;
using System.Buffers;
using System.Buffers.Binary;
using System.IO;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace SilentHunter.FileFormats.IO;

internal sealed class AsyncBinaryReader(Stream input, Encoding? encoding = null, bool leaveOpen = true)
    : BinaryReader(input, encoding ?? Encoding.UTF8, leaveOpen)
{
    private readonly Stream _stream = input;
    private readonly byte[] _buffer = new byte[8];

    public async ValueTask<sbyte> ReadSByteAsync(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 1, cancellationToken).ConfigureAwait(false);
        return (sbyte)_buffer[0];
    }

    public async ValueTask<byte> ReadByteAsync(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 1, cancellationToken).ConfigureAwait(false);
        return _buffer[0];
    }

    public async ValueTask<short> ReadInt16Async(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 2, cancellationToken).ConfigureAwait(false);
        return BinaryPrimitives.ReadInt16LittleEndian(_buffer.AsSpan(0, 2));
    }

    public async ValueTask<ushort> ReadUInt16Async(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 2, cancellationToken).ConfigureAwait(false);
        return BinaryPrimitives.ReadUInt16LittleEndian(_buffer.AsSpan(0, 2));
    }

    public async ValueTask<int> ReadInt32Async(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 4, cancellationToken).ConfigureAwait(false);
        return BinaryPrimitives.ReadInt32LittleEndian(_buffer.AsSpan(0, 4));
    }

    public async ValueTask<uint> ReadUInt32Async(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 4, cancellationToken).ConfigureAwait(false);
        return BinaryPrimitives.ReadUInt32LittleEndian(_buffer.AsSpan(0, 4));
    }

    public async ValueTask<long> ReadInt64Async(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 8, cancellationToken).ConfigureAwait(false);
        return BinaryPrimitives.ReadInt64LittleEndian(_buffer.AsSpan(0, 8));
    }

    public async ValueTask<ulong> ReadUInt64Async(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 8, cancellationToken).ConfigureAwait(false);
        return BinaryPrimitives.ReadUInt64LittleEndian(_buffer.AsSpan(0, 8));
    }

    public async ValueTask<float> ReadSingleAsync(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 4, cancellationToken).ConfigureAwait(false);
        if (!BitConverter.IsLittleEndian)
        {
            Array.Reverse(_buffer, 0, 4);
        }

        return BitConverter.ToSingle(_buffer, 0);
    }

    public async ValueTask<double> ReadDoubleAsync(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 8, cancellationToken).ConfigureAwait(false);
        if (!BitConverter.IsLittleEndian)
        {
            Array.Reverse(_buffer, 0, 8);
        }

        return BitConverter.ToDouble(_buffer, 0);
    }

    public async ValueTask<bool> ReadBooleanAsync(CancellationToken cancellationToken = default)
    {
        await _stream.ReadExactlyAsync(_buffer, 1, cancellationToken).ConfigureAwait(false);
        return BitConverter.ToBoolean(_buffer, 0);
    }

    public ValueTask<string> ReadStringAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Sync reading due to complexity of decoding.
        return new ValueTask<string>(ReadString());
    }

    public ValueTask<char> ReadCharAsync(CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Sync reading due to complexity of decoding.
        return new ValueTask<char>(ReadChar());
    }

    public ValueTask<char[]> ReadCharsAsync(int count, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Sync reading due to complexity of decoding.
        return new ValueTask<char[]>(ReadChars(count));
    }

    public async ValueTask<byte[]> ReadBytesAsync(int count, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        byte[] buffer = ArrayPool<byte>.Shared.Rent(count);
        try
        {
            await _stream.ReadExactlyAsync(buffer, count, cancellationToken).ConfigureAwait(false);
            return [.. buffer.AsSpan().Slice(0, count)];
        }
        finally
        {
            ArrayPool<byte>.Shared.Return(buffer);
        }
    }
}
