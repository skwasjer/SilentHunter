#nullable enable
using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace SilentHunter.FileFormats.IO;

internal static class StreamExtensions
{
    public static async ValueTask ReadExactlyAsync(this Stream stream, byte[] buffer, int count, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (buffer is null)
        {
            throw new ArgumentNullException(nameof(buffer));
        }

        if (count < 0 || count > buffer.Length)
        {
            throw new ArgumentOutOfRangeException(nameof(count));
        }

        int totalBytesRead = 0;
        while (totalBytesRead < count)
        {
            int bytesRead = await stream.ReadAsync(
                    buffer,
                    totalBytesRead,
                    count - totalBytesRead,
                    cancellationToken)
                .ConfigureAwait(false);
            if (bytesRead == 0)
            {
                throw new EndOfStreamException("Unable to read the requested number of bytes from the stream.");
            }

            totalBytesRead += bytesRead;
        }
    }
}
