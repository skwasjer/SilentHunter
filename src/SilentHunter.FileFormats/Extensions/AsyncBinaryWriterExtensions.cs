using System;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Extensions;

internal static class AsyncBinaryWriterExtensions
{
    private static readonly Type ColorType = typeof(System.Drawing.Color);

    /// <summary>
    /// Writes a string to the underlying stream. The string is terminated using a '\0' character.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The string to write.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static ValueTask WriteNullTerminatedStringAsync
    (
        this AsyncBinaryWriter writer,
        string value,
        CancellationToken cancellationToken = default)
    {
        return writer.WriteStringAsync(value, '\0', cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Writes a fixed length string to the underlying stream. If the string is shorter that <paramref name="fixedLength" />, it is padded using <paramref name="padWith" />
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The string to write.</param>
    /// <param name="fixedLength">The fixed length of the string.</param>
    /// <param name="padWith">The character to pad the string with.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="ArgumentException"></exception>
    public static ValueTask WriteStringAsync
    (
        this AsyncBinaryWriter writer,
        string value,
        int fixedLength,
        char padWith = '\0',
        CancellationToken cancellationToken = default)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        if (value.Length > fixedLength)
        {
            throw new ArgumentOutOfRangeException(nameof(fixedLength), "The length of the value exceeds the fixed length.");
        }

        return writer.WriteStringAsync(value.PadRight(fixedLength, padWith), false, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Writes a string to the underlying stream. If <paramref name="lengthPrefixed" /> is true, the behavior is identical to the Write method of BinaryWriter. When false, the length prefix is skipped and the string is directly written to stream using the <see cref="Encoding" /> specified for the writer.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The string to write.</param>
    /// <param name="lengthPrefixed">True to write as length prefixed string, false to write the string without length prefix.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static async ValueTask WriteStringAsync
    (
        this AsyncBinaryWriter writer,
        string value,
        bool lengthPrefixed,
        CancellationToken cancellationToken = default)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        if (lengthPrefixed)
        {
            await writer.WriteStringAsync(value, cancellationToken).ConfigureAwait(false);
        }
        else
        {
            foreach (char ch in value)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await writer.WriteCharAsync(ch, cancellationToken).ConfigureAwait(false);
            }
        }
    }

    /// <summary>
    /// Writes a string to the underlying stream. The string is terminated using the specified <paramref name="terminatingCharacter" />
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The string to write.</param>
    /// <param name="terminatingCharacter">The terminating character.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static async ValueTask WriteStringAsync
    (
        this AsyncBinaryWriter writer,
        string value,
        char terminatingCharacter,
        CancellationToken cancellationToken = default)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        await writer.WriteStringAsync(value, false, cancellationToken).ConfigureAwait(false);
        await writer.WriteCharAsync(terminatingCharacter, cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Writes a structure/class of specified type to the current stream and advances the current position of the stream by the size of the structure in bytes.
    /// </summary>
    /// <param name="writer">The writer.</param>
    /// <param name="value">The structure to write to the stream.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static async ValueTask WriteStructAsync
    (
        this AsyncBinaryWriter writer,
        object value,
        CancellationToken cancellationToken = default)
    {
        if (value is null)
        {
            throw new ArgumentNullException(nameof(value));
        }

        Type type = value.GetType();
        if (type == typeof(bool))
        {
            await writer.WriteByteAsync((bool)value ? (byte)1 : (byte)0, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (type == typeof(byte[]))
        {
            await writer.WriteBytesAsync((byte[])value, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (type.IsArray)
        {
            foreach (object item in (Array)value)
            {
                cancellationToken.ThrowIfCancellationRequested();
                await writer.WriteStructAsync(item, cancellationToken).ConfigureAwait(false);
            }

            return;
        }

        if (type == ColorType)
        {
            var color = (System.Drawing.Color)value;
            await writer.WriteByteAsync(color.A, cancellationToken).ConfigureAwait(false);
            await writer.WriteByteAsync(color.R, cancellationToken).ConfigureAwait(false);
            await writer.WriteByteAsync(color.G, cancellationToken).ConfigureAwait(false);
            await writer.WriteByteAsync(color.B, cancellationToken).ConfigureAwait(false);
            return;
        }

        if (type.IsEnum)
        {
            type = Enum.GetUnderlyingType(type);
            value = Convert.ChangeType(value, type);
        }

        int structSize = Marshal.SizeOf(type);
        byte[] structData = new byte[structSize];
        IntPtr hStruct = IntPtr.Zero;
        try
        {
            hStruct = Marshal.AllocHGlobal(structSize);
            Marshal.StructureToPtr(value, hStruct, true);
            Marshal.Copy(hStruct, structData, 0, structData.Length);
        }
        finally
        {
            if (hStruct != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(hStruct);
            }
        }

        await writer.WriteBytesAsync(structData, cancellationToken).ConfigureAwait(false);
    }
}
