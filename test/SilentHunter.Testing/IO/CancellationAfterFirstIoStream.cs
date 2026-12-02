namespace SilentHunter.Testing.IO;

public sealed class CancellationAfterFirstIoStream : MemoryStream
{
    private readonly CancellationTokenSource _cancellationTokenSource;
    private readonly int _cancelAfterOperations;
    private readonly bool _cancelOnSynchronousIo;
    private int _completedOperations;

    public CancellationAfterFirstIoStream(byte[] buffer, CancellationTokenSource cancellationTokenSource, int cancelAfterOperations = 1, bool cancelOnSynchronousIo = false)
        : base(buffer)
    {
        _cancellationTokenSource = cancellationTokenSource;
        _cancelAfterOperations = cancelAfterOperations;
        _cancelOnSynchronousIo = cancelOnSynchronousIo;
    }

    public CancellationAfterFirstIoStream(CancellationTokenSource cancellationTokenSource, int cancelAfterOperations = 1, bool cancelOnSynchronousIo = false)
    {
        _cancellationTokenSource = cancellationTokenSource;
        _cancelAfterOperations = cancelAfterOperations;
        _cancelOnSynchronousIo = cancelOnSynchronousIo;
    }

    public override int Read(byte[] buffer, int offset, int count)
    {
        int bytesRead = base.Read(buffer, offset, count);
        CancelAfterConfiguredOperation();
        return bytesRead;
    }

#if NET8_0_OR_GREATER
    public override int Read(Span<byte> buffer)
    {
        int bytesRead = base.Read(buffer);
        CancelAfterConfiguredOperation();
        return bytesRead;
    }
#endif

    public override void Write(byte[] buffer, int offset, int count)
    {
        base.Write(buffer, offset, count);
        if (_cancelOnSynchronousIo)
        {
            CancelAfterConfiguredOperation();
        }
    }

#if NET8_0_OR_GREATER
    public override void Write(ReadOnlySpan<byte> buffer)
    {
        base.Write(buffer);
        if (_cancelOnSynchronousIo)
        {
            CancelAfterConfiguredOperation();
        }
    }
#endif

    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        int bytesRead = await base.ReadAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
        CancelAfterConfiguredOperation();
        return bytesRead;
    }

    public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        await base.WriteAsync(buffer, offset, count, cancellationToken).ConfigureAwait(false);
        CancelAfterConfiguredOperation();
    }

    private void CancelAfterConfiguredOperation()
    {
        _completedOperations++;
        if (_completedOperations < _cancelAfterOperations)
        {
            return;
        }

        _cancellationTokenSource.Cancel();
    }
}
