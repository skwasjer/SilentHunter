#nullable enable
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Drawing;
using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Off;

/// <summary>
/// Represents an OFF file parser (font file).
/// </summary>
public sealed class OffFile : KeyedCollection<char, OffCharacter>, ISilentHunterFile<OffCharacter>
{
    /// <summary>
    /// Initializes a new instance of the <see cref="OffFile" /> class.
    /// </summary>
    public OffFile()
        : base(EqualityComparer<char>.Default, -1)
    {
    }

    /// <summary>
    /// Gets or sets the character spacing.
    /// </summary>
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    public Point CharacterSpacing { get; set; }

    IList<OffCharacter> ISilentHunterFile<OffCharacter>.Items => this;

    /// <inheritdoc />
    protected override char GetKeyForItem(OffCharacter item)
    {
        return item.Character;
    }

    /// <summary>
    /// Loads from specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream to load from.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="OffFileException">Thrown when a parsing error occurs.</exception>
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

        cancellationToken.ThrowIfCancellationRequested();

        using var reader = new BinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        long itemStartPosition = 0;
        try
        {
            int characterCount = reader.ReadInt32();
            Point characterSpacing = reader.ReadStruct<Point>();
            cancellationToken.ThrowIfCancellationRequested();

            CharacterSpacing = characterSpacing;

            Clear();
            for (int i = 0; i < characterCount; i++)
            {
                cancellationToken.ThrowIfCancellationRequested();

                itemStartPosition = reader.BaseStream.Position;
                var character = new OffCharacter();
                await ((IRawSerializable)character).DeserializeAsync(reader.BaseStream, cancellationToken).ConfigureAwait(false);

                Add(character);
            }

            if (reader.BaseStream.Position != reader.BaseStream.Length)
            {
                throw new SilentHunterParserException($"The stream contains unexpected data at 0x{reader.BaseStream.Position:x8}");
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
            throw new OffFileException(Count, itemStartPosition, "The file could not be read due to a parser error.", ex);
        }
    }

    /// <summary>
    /// Saves to specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="OffFileException">Thrown when a parsing error occurs.</exception>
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

        cancellationToken.ThrowIfCancellationRequested();

        using var writer = new BinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        long itemStartPosition = 0;
        int itemIndex = -1;
        try
        {
            writer.Write(Count);
            writer.WriteStruct(CharacterSpacing);

            foreach (OffCharacter character in this)
            {
                cancellationToken.ThrowIfCancellationRequested();

                itemStartPosition = writer.BaseStream.Position;
                itemIndex++;
                await ((IRawSerializable)character).SerializeAsync(writer.BaseStream, cancellationToken).ConfigureAwait(false);
            }

            writer.Flush();
            // Check for cancellation one last time before completion.
            cancellationToken.ThrowIfCancellationRequested();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw new OffFileException(itemIndex, itemStartPosition, "The file could not be written due to a parser error.", ex);
        }
    }
}
