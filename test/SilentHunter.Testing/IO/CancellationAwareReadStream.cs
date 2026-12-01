using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SilentHunter.Testing.IO;

public sealed class CancellationAwareReadStream : MemoryStream
{
    private readonly TaskCompletionSource<CancellationToken> _readStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<CancellationToken> ReadStarted => _readStarted.Task;

    public override async Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        _readStarted.TrySetResult(cancellationToken);
        await Task.Delay(Timeout.Infinite, cancellationToken);
        return 0;
    }
}
