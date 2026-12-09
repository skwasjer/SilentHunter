#nullable enable
using System.Collections.ObjectModel;
using System.Reflection;
using SilentHunter.FileFormats.ChunkedFiles;
using SilentHunter.FileFormats.Dat.Chunks;

namespace SilentHunter.FileFormats.Dat;

/// <summary>
/// Chunk resolver that returns the chunk type that is associated with a given magic.
/// </summary>
public class DatChunkResolver : IChunkResolver<DatFile.Magics>
{
    private static readonly Lazy<ReadOnlyDictionary<DatFile.Magics, Type>> ResolvedTypes = new(LoadTypes, LazyThreadSafetyMode.PublicationOnly);
    private readonly IReadOnlyDictionary<DatFile.Magics, Type> _resolvedTypes;

    /// <summary>
    /// Initializes a new instance using the shared cache of discovered chunk types.
    /// </summary>
    public DatChunkResolver()
        : this(ResolvedTypes.Value)
    {
    }

    internal DatChunkResolver(IReadOnlyDictionary<DatFile.Magics, Type> resolvedTypes)
    {
        _resolvedTypes = resolvedTypes ?? throw new ArgumentNullException(nameof(resolvedTypes));
    }

    private static ReadOnlyDictionary<DatFile.Magics, Type> LoadTypes()
    {
        return LoadTypes(typeof(DatFile).Assembly.DefinedTypes);
    }

    internal static ReadOnlyDictionary<DatFile.Magics, Type> LoadTypes(IEnumerable<TypeInfo> definedTypes)
    {
        var types = definedTypes
            .Where(t =>
                t.IsClass
                && !t.IsAbstract
                && t.UnderlyingSystemType != typeof(DatChunk)
                && typeof(DatChunk).IsAssignableFrom(t.UnderlyingSystemType))
            .Select(t =>
            {
                string chunkName = t.Name;
                if (chunkName.EndsWith("Chunk"))
                {
                    chunkName = chunkName.Substring(0, t.Name.Length - "Chunk".Length);
                }

                if (!Enum.TryParse(chunkName, out DatFile.Magics magic)
                    || !Enum.IsDefined(typeof(DatFile.Magics), magic)
                    || Enum.GetName(typeof(DatFile.Magics), magic) != chunkName)
                {
                    throw new InvalidOperationException($"Chunk type '{t.FullName}' does not correspond to a defined DAT magic.");
                }

                return magic == DatFile.Magics.Unknown
                    ? null
                    : new { Magic = magic, Type = t.UnderlyingSystemType };
            })
            .Where(t => t is not null)
            .ToDictionary(
                kvp => kvp!.Magic,
                kvp => kvp!.Type
            );

        return new ReadOnlyDictionary<DatFile.Magics, Type>(types);
    }

    /// <summary>
    /// Resolves the type that is associated with the specified magic.
    /// </summary>
    /// <param name="magic">The magic to resolve a type for.</param>
    /// <returns>The type or null if the magic is not supported/implemented.</returns>
    public Type? Resolve(DatFile.Magics magic)
    {
        if (magic == DatFile.Magics.Unknown)
        {
            return null;
        }

        if (_resolvedTypes.TryGetValue(magic, out Type? value))
        {
            return value;
        }

        return null;
    }

    /// <summary>
    /// Resolves the type that is associated with the specified magic.
    /// </summary>
    /// <param name="magic">The magic to resolve a type for.</param>
    /// <returns>The type or null if the magic is not supported/implemented.</returns>
    Type? IChunkResolver.Resolve(object magic)
    {
        return Resolve((DatFile.Magics)magic);
    }
}
