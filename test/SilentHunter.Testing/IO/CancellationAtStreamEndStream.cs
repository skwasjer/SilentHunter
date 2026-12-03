namespace SilentHunter.Testing.IO;

public sealed class CancellationAtStreamEndStream : MemoryStream
{
    private readonly CancellationTokenSource _cancellationTokenSource;
    private readonly bool _cancelOnEndCheck;
    private readonly bool _cancelOnReadEnd;

    public CancellationAtStreamEndStream(byte[] buffer, CancellationTokenSource cancellationTokenSource, bool cancelOnEndCheck = false, bool cancelOnReadEnd = true)
        : base(buffer)
    {
        _cancellationTokenSource = cancellationTokenSource;
        _cancelOnEndCheck = cancelOnEndCheck;
        _cancelOnReadEnd = cancelOnReadEnd;
    }

    public override long Length
    {
        get
        {
            long length = base.Length;
            if (_cancelOnEndCheck && Position >= length)
            {
                _cancellationTokenSource.Cancel();
            }

            return length;
        }
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        int bytesRead = base.Read(buffer, offset, count);
        CancelIfAtEnd();
        return bytesRead;
    }

    public override int ReadByte()
    {
        int value = base.ReadByte();
        CancelIfAtEnd();
        return value;
    }

#if NET8_0_OR_GREATER
    public override int Read(Span<byte> buffer)
    {
        int bytesRead = base.Read(buffer);
        CancelIfAtEnd();
        return bytesRead;
    }
#endif

    private void CancelIfAtEnd()
    {
        if (_cancelOnReadEnd && Position >= base.Length)
        {
            _cancellationTokenSource.Cancel();
        }
    }
}