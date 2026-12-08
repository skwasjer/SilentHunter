namespace SilentHunter.Testing.IO;

public sealed class DisposalTrackingStream : MemoryStream
{
    public DisposalTrackingStream()
    {
    }

    public DisposalTrackingStream(byte[] buffer)
        : base(buffer)
    {
    }

    public bool IsDisposed { get; private set; }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            IsDisposed = true;
        }

        base.Dispose(disposing);
    }
}