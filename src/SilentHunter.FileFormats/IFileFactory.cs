using System;

namespace SilentHunter.FileFormats;

/// <summary>
/// A service to create new instances of <see cref="ISilentHunterFile" />.
/// </summary>
public interface IFileFactory
{
    /// <summary>
    /// Creates a file of type <typeparamref name="TFile" />.
    /// </summary>
    /// <remarks>
    /// The caller is responsible for disposal, if the file implements <see cref="IDisposable" />.
    /// Returned instances are not tracked by the DI container, and not automatically disposed.
    /// </remarks>
    /// <typeparam name="TFile">The type of the file.</typeparam>
    /// <returns>A new file instance.</returns>
    TFile CreateFile<TFile>()
        where TFile : ISilentHunterFile;

    /// <summary>
    /// Creates a file with item type <typeparamref name="TItem" />.
    /// </summary>
    /// <remarks>
    /// The caller is responsible for disposal, if the file implements <see cref="IDisposable" />.
    /// Returned instances are not tracked by the DI container, and not automatically disposed.
    /// </remarks>
    /// <typeparam name="TItem">The type of the item the file supports.</typeparam>
    /// <returns>A new file instance.</returns>
    ISilentHunterFile<TItem> CreateFileOf<TItem>()
        where TItem : class;
}
