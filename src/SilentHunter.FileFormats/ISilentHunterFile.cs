#nullable enable
namespace SilentHunter.FileFormats;

/// <summary>
/// Describes means of loading/saving Silent Hunter files.
/// </summary>
public interface ISilentHunterFile
{
    /// <summary>
    /// Loads from specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream to load from.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="IOException">Thrown when an IO error occurs.</exception>
    /// <exception cref="SilentHunterParserException">Thrown when a parsing error occurs.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream" /> is null.</exception>
    /// <remarks>
    /// If loading is canceled or fails, this instance may be cleared or partially populated. Its state should be treated as undefined until a later successful load.
    /// </remarks>
    Task LoadAsync(Stream stream, CancellationToken cancellationToken = default);

    /// <summary>
    /// Saves to specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream to write to.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    /// <exception cref="IOException">Thrown when an IO error occurs.</exception>
    /// <exception cref="SilentHunterParserException">Thrown when a parsing error occurs.</exception>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="stream" /> is null.</exception>
    /// <remarks>
    /// If saving is canceled or fails, the target stream may contain partial output. The stream is not rolled back and should not be treated as a valid file.
    /// </remarks>
    Task SaveAsync(Stream stream, CancellationToken cancellationToken = default);
}

/// <summary>
/// Describes means of loading/saving Silent Hunter files.
/// </summary>
public interface ISilentHunterFile<T> : ISilentHunterFile
{
    /// <summary>
    /// Gets the items in the file.
    /// </summary>
    /// <remarks>
    /// <para>If <see cref="ISilentHunterFile.LoadAsync" /> is called, it replaces the items in this collection with the items loaded from the file.</para>
    /// <para>If <see cref="ISilentHunterFile.SaveAsync" /> is called, it saves the items in this collection to the file.</para>
    /// </remarks>
    IList<T> Items { get; }
}
