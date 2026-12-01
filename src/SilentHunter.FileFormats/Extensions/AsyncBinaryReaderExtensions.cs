using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Extensions;

/// <summary>
/// Extensions for <see cref="BinaryReader" />.
/// </summary>
internal static class AsyncBinaryReaderExtensions
{
    private static readonly Type ColorType = typeof(System.Drawing.Color);

    /// <summary>
    /// Reads a structure/class of <typeparamref name="T" /> from the current stream and advances the current position of the stream by the size of the structure in bytes.
    /// </summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="reader">The binary reader.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An object of specified type, read from the stream.</returns>
    public static async ValueTask<T> ReadStructAsync<T>
    (
        this AsyncBinaryReader reader,
        CancellationToken cancellationToken = default)
    {
        return (T)await reader.ReadStructAsync(typeof(T), cancellationToken).ConfigureAwait(false);
    }

    /// <summary>
    /// Reads a structure/class of <paramref name="type" /> from the current stream and advances the current position of the stream by the size of the structure in bytes.
    /// </summary>
    /// <param name="reader">The binary reader.</param>
    /// <param name="type">The type to read.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An object of specified type, read from the stream.</returns>
    public static async ValueTask<object> ReadStructAsync
    (
        this AsyncBinaryReader reader,
        Type type,
        CancellationToken cancellationToken = default)
    {
        // Take care of nullable types. Although we can't read null values from a stream, the caller expects the underlying type.
        Type targetType = Nullable.GetUnderlyingType(type) ?? type;

        // Booleans are deserialized as byte 0 = false, otherwise = true.
        if (targetType == typeof(bool))
        {
            return await reader.ReadByteAsync(cancellationToken).ConfigureAwait(false) > 0;
        }

        if (targetType == ColorType)
            // The color struct cannot be deserialized using interop.
        {
            int clr = await reader.ReadInt32Async(cancellationToken).ConfigureAwait(false);
            return System.Drawing.Color.FromArgb(BinaryPrimitives.ReverseEndianness(clr));
        }

        // If the type is enum, we have to deserialize using underlying type.
        Type enumType = null;
        if (targetType.IsEnum)
        {
            enumType = targetType;
            targetType = Enum.GetUnderlyingType(targetType);
        }

        // Determine size of requested structure and read the struct.
        int structSize = Marshal.SizeOf(targetType);
        object value = await reader.ReadStructAsync(targetType, structSize, cancellationToken).ConfigureAwait(false);

        // If enum, cast back to the enum type.
        if (enumType != null)
        {
            value = Enum.ToObject(enumType, value);
        }

        return value;
    }

    /// <summary>
    /// Reads a structure/class of <typeparamref name="T" /> from the current stream and advances the current position of the stream by the size of the structure in bytes.
    /// </summary>
    /// <typeparam name="T">The type to read.</typeparam>
    /// <param name="reader">The binary reader.</param>
    /// <param name="structSize">The size of the structure.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An object of specified type, read from the stream.</returns>
    public static ValueTask<object> ReadStructAsync<T>
    (
        this AsyncBinaryReader reader,
        int structSize,
        CancellationToken cancellationToken = default)
    {
        return reader.ReadStructAsync(typeof(T), structSize, cancellationToken);
    }

    /// <summary>
    /// Reads a structure/class of specified <paramref name="type" /> from the current stream and advances the current position of the stream by the size of the structure in bytes.
    /// </summary>
    /// <param name="reader">The binary reader.</param>
    /// <param name="type">The type to read.</param>
    /// <param name="structSize">The size of the structure.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>An object of specified type, read from the stream.</returns>
    /// <exception cref="EndOfStreamException">Thrown when the requested <paramref name="structSize" /> exceeds the remaining available data.</exception>
    public static async ValueTask<object> ReadStructAsync
    (
        this AsyncBinaryReader reader,
        Type type,
        int structSize,
        CancellationToken cancellationToken = default)
    {
        // Read bytes from stream.
        byte[] structData = await reader.ReadBytesAsync(structSize, cancellationToken).ConfigureAwait(false);

        // Check if data read matches requested.
        if (structData.Length != structSize)
        {
            throw new EndOfStreamException("Unable to read beyond the end of the stream.");
        }

        // Copy byte array to unmanaged memory block.
        object value;
        IntPtr hBuffer = IntPtr.Zero;
        try
        {
            hBuffer = Marshal.AllocHGlobal(structSize);
            Marshal.Copy(structData, 0, hBuffer, structSize);
            // Marshal the unmanaged memory pointer back to a typed object.
            value = Marshal.PtrToStructure(hBuffer, type);
        }
        finally
        {
            // Free memory.
            if (hBuffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(hBuffer);
            }
        }

        return value;
    }

    /// <summary>
    /// Reads a string from the current stream, using specified number of characters.
    /// </summary>
    /// <param name="reader">The binary reader.</param>
    /// <param name="characters">The number of characters to read.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The string.</returns>
    public static async ValueTask<string> ReadStringAsync
    (
        this AsyncBinaryReader reader,
        int characters,
        CancellationToken cancellationToken = default)
    {
        var buffer = new StringBuilder();
        for (int i = 0; i < characters; i++)
        {
            char ch = await reader.ReadCharAsync(cancellationToken).ConfigureAwait(false);
            buffer.Append(ch);
        }

        return buffer.ToString();
    }

    /// <summary>
    /// Reads a string from the current stream. The stream is read until one of the characters is found. The terminating character is not included in the returned string.
    /// </summary>
    /// <param name="reader">The binary reader.</param>
    /// <param name="terminatingCharacters">The terminating characters.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The string.</returns>
    /// <remarks>Note that the behavior is different from ReadStringAsync which takes a string for a terminator.</remarks>
    public static async ValueTask<string> ReadStringAsync
    (
        this AsyncBinaryReader reader,
        char[] terminatingCharacters,
        CancellationToken cancellationToken = default)
    {
        IList<char> tc = terminatingCharacters;
        var buffer = new StringBuilder();
        while (true)
        {
            char ch = await reader.ReadCharAsync(cancellationToken).ConfigureAwait(false);
            if (tc.Contains(ch))
            {
                break;
            }

            buffer.Append(ch);
        }

        return buffer.ToString();
    }

    /// <summary>
    /// Reads a null terminated string from the current stream. The stream is read until the null character is found. The terminating character is not included in the returned string.
    /// </summary>
    /// <param name="reader">The binary reader.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public static ValueTask<string> ReadNullTerminatedStringAsync(this AsyncBinaryReader reader, CancellationToken cancellationToken = default)
    {
        return reader.ReadStringAsync(['\0'], cancellationToken);
    }

    /// <summary>
    /// Reads a string from the current stream. The stream is read until the specified character is found. The terminating character is not included in the returned string.
    /// </summary>
    /// <param name="reader">The binary reader.</param>
    /// <param name="terminatingCharacter">The terminating character.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The string.</returns>
    public static ValueTask<string> ReadStringAsync(this AsyncBinaryReader reader, char terminatingCharacter, CancellationToken cancellationToken = default)
    {
        return reader.ReadStringAsync([terminatingCharacter], cancellationToken);
    }

    /// <summary>
    /// Reads a string from the current stream. The stream is read until the terminating string is found. The terminating string is not included in the returned string.
    /// </summary>
    /// <param name="reader">The binary reader.</param>
    /// <param name="terminatingString">The terminating string.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <returns>The string.</returns>
    /// <remarks>Note that the behavior is different from ReadStringAsync which takes a character array for a terminator.</remarks>
    public static async ValueTask<string> ReadStringAsync(this AsyncBinaryReader reader, string terminatingString, CancellationToken cancellationToken = default)
    {
        if (terminatingString == null)
        {
            throw new ArgumentNullException(nameof(terminatingString));
        }

        if (terminatingString == string.Empty)
        {
            throw new ArgumentException("Specify the terminating string.", nameof(terminatingString));
        }

        char[] tc = terminatingString.ToCharArray();
        int pos = 0;
        var buffer = new StringBuilder();
        char ch = await reader.ReadCharAsync(cancellationToken).ConfigureAwait(false);
        while (true)
        {
            while (tc[pos] == ch)
            {
                if (++pos == tc.Length)
                {
                    return buffer.ToString();
                }

                // Read next.
                ch = await reader.ReadCharAsync(cancellationToken).ConfigureAwait(false);
            }

            if (pos > 0)
            {
                buffer.Append(terminatingString.Substring(0, pos));
                pos = 0;
            }
            else
            {
                buffer.Append(ch);
                // Read next.
                ch = await reader.ReadCharAsync(cancellationToken).ConfigureAwait(false);
            }
        }
    }
}
