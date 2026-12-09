#nullable enable
using System.Collections.ObjectModel;

using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Sdl;

/// <summary>
/// Represents an SDL file parser.
/// </summary>
public sealed class SdlFile : KeyedCollection<string, SoundInfo>, ISilentHunterFile<SoundInfo>
{
    private const string S3DAssemblyPath = "Sdl.dll";

    /// <summary>
    /// Initializes a new instance of the <see cref="SdlFile" /> class.
    /// </summary>
    public SdlFile()
        : base(EqualityComparer<string>.Default, -1)
    {
    }

    IList<SoundInfo> ISilentHunterFile<SoundInfo>.Items => this;

    /// <inheritdoc />
    protected override string GetKeyForItem(SoundInfo item)
    {
        return item.Name;
    }

    /// <summary>
    /// Loads from specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream to load from.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="SdlFileException">Thrown when a parsing error occurs.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream" /> is null.</exception>
    /// <remarks>
    /// If loading is canceled or fails, this instance may be cleared or partially populated. Its state should be treated as undefined until a later successful load.
    /// </remarks>
    public async Task LoadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (!stream.CanRead)
        {
            throw new ArgumentException("The stream does not support reading.", nameof(stream));
        }

        cancellationToken.ThrowIfCancellationRequested();
        Clear();

        long itemStartPosition = 0;
        try
        {
            while (stream.Position < stream.Length)
            {
                cancellationToken.ThrowIfCancellationRequested();

                itemStartPosition = stream.Position;
                var sndInfo = new SoundInfo();
                await ((IRawSerializable)sndInfo).DeserializeAsync(stream, cancellationToken).ConfigureAwait(false);

                // S3D adds this, so ignore.
                if (string.Compare(sndInfo.Name, S3DAssemblyPath, StringComparison.OrdinalIgnoreCase) == 0)
                {
                    continue;
                }

                Add(sndInfo);
            }

            // Check for cancellation one last time before completion.
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new SdlFileException(Count, itemStartPosition, "The file could not be read due to a parser error.", ex);
        }
    }

    /// <summary>
    /// Saves to specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="SdlFileException">Thrown when a parsing error occurs.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream" /> is null.</exception>
    /// <remarks>
    /// If saving is canceled or fails, the target stream may contain partial output. The stream is not rolled back and should not be treated as a valid file.
    /// </remarks>
    public async Task SaveAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        if (stream is null)
        {
            throw new ArgumentNullException(nameof(stream));
        }

        if (!stream.CanWrite)
        {
            throw new ArgumentException("The stream does not support writing.", nameof(stream));
        }

        cancellationToken.ThrowIfCancellationRequested();
        long itemStartPosition = 0;
        int itemIndex = -1;
        try
        {
            foreach (SoundInfo sndInfo in this)
            {
                cancellationToken.ThrowIfCancellationRequested();

                itemStartPosition = stream.Position;
                itemIndex++;
                await ((IRawSerializable)sndInfo).SerializeAsync(stream, cancellationToken).ConfigureAwait(false);
            }

            // Check for cancellation one last time before completion.
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new SdlFileException(itemIndex, itemStartPosition, "The file could not be read due to a parser error.", ex);
        }
    }
}
