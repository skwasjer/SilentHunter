using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SilentHunter.Testing.IO;

public sealed class OneByteAtATimeStream(byte[] buffer) : MemoryStream(buffer)
{
    public override Task<int> ReadAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
    {
        return base.ReadAsync(buffer, offset, Math.Min(1, count), cancellationToken);
    }
}
