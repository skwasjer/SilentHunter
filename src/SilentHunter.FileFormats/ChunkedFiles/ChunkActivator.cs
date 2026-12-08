#nullable enable
using System.Reflection;

namespace SilentHunter.FileFormats.ChunkedFiles;

/// <summary>
/// Represents an activator for creating chunks without injecting dependencies.
/// </summary>
public class ChunkActivator : IChunkActivator
{
    /// <inheritdoc />
    public IChunk Create(Type chunkType, object? magic)
    {
        if (chunkType is null)
        {
            throw new ArgumentNullException(nameof(chunkType));
        }

        ConstructorInfo? constructor = GetConstructor(chunkType, Type.EmptyTypes);
        if (constructor is not null)
        {
            return (IChunk)constructor.Invoke(null);
        }

        if (magic is not null)
        {
            constructor = GetConstructor(chunkType, [magic.GetType()]);
            if (constructor is not null)
            {
                return (IChunk)constructor.Invoke([magic]);
            }
        }

        throw new InvalidOperationException($"No suitable constructor could be found for type '{chunkType}'.");
    }

    private static ConstructorInfo? GetConstructor(Type chunkType, Type[] argTypes)
    {
        return chunkType.GetConstructor(
            BindingFlags.Public | BindingFlags.Instance,
            null,
            argTypes,
            null
        );
    }
}
