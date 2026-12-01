using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SilentHunter.Testing.IO;

public sealed class CancellationAwareWriteStream : MemoryStream
{
    private readonly TaskCompletionSource<CancellationToken> _writeStarted = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public Task<CancellationToken> WriteStarted => _writeStarted.Task;

    public override async Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        _writeStarted.TrySetResult(cancellationToken);
        await Task.Delay(Timeout.Infinite, cancellationToken);
    }
}