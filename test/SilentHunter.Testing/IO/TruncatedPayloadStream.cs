namespace SilentHunter.Testing.IO;

public sealed class TruncatedPayloadStream(byte[] buffer) : MemoryStream(buffer)
{
    public override long Length => base.Length + 2;
}
