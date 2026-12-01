namespace SilentHunter.Testing.IO;

public sealed class CancellationAfterFirstIoStream : MemoryStream
{
    private readonly CancellationTokenSource _cancellationTokenSource;
    private readonly int _cancelAfterOperations;
    private int _completedOperations;

    public CancellationAfterFirstIoStream(byte[] buffer, CancellationTokenSource cancellationTokenSource, int cancelAfterOperations = 1)
        : base(buffer)
    {
        _cancellationTokenSource = cancellationTokenSource;
        _cancelAfterOperations = cancelAfterOperations;
    }

    public CancellationAfterFirstIoStream(CancellationTokenSource cancellationTokenSource, int cancelAfterOperations = 1)
    {
        _cancellationTokenSource = cancellationTokenSource;
        _cancelAfterOperations = cancelAfterOperations;
    }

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
