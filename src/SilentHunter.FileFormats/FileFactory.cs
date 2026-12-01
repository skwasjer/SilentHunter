#nullable enable
using System;
using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;
using SilentHunter.FileFormats.Dat;
using SilentHunter.FileFormats.Dat.Chunks;
using SilentHunter.FileFormats.Off;
using SilentHunter.FileFormats.Sdl;

namespace SilentHunter.FileFormats;

internal sealed class FileFactory(IServiceProvider services) : IFileFactory
{
    private static readonly Dictionary<Type, Type> TypeMap = new()
    {
        { typeof(DatChunk), typeof(DatFile) },
        { typeof(SoundInfo), typeof(SdlFile) },
        { typeof(OffCharacter), typeof(OffFile) }
    };

    private readonly IServiceProvider _services = services ?? throw new ArgumentNullException(nameof(services));

    /// <inheritdoc />
    public TFile CreateFile<TFile>()
        where TFile : ISilentHunterFile
    {
        return ActivatorUtilities.CreateInstance<TFile>(_services);
    }

    /// <inheritdoc />
    public ISilentHunterFile<TItem> CreateFileOf<TItem>()
        where TItem : class
    {
        if (!TypeMap.TryGetValue(typeof(TItem), out Type? fileType))
        {
            throw new InvalidOperationException("Unsupported item type.");
        }

        return (ISilentHunterFile<TItem>)ActivatorUtilities.CreateInstance(_services, fileType);
    }
}
