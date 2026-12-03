namespace SilentHunter.Testing.IO;

public sealed class FlushCountingStream : MemoryStream
{
    public int SynchronousFlushCallCount { get; private set; }

    public int AsynchronousFlushCallCount { get; private set; }

    public override void Flush()
    {
        SynchronousFlushCallCount++;
        base.Flush();
    }

    public override Task FlushAsync(CancellationToken cancellationToken)
    {
        AsynchronousFlushCallCount++;
        return base.FlushAsync(cancellationToken);
    }
}