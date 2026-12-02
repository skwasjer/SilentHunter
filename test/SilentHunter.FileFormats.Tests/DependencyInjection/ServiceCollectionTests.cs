using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SilentHunter.FileFormats.Dat;
using SilentHunter.FileFormats.Dat.Chunks;
using SilentHunter.FileFormats.Off;
using SilentHunter.FileFormats.Sdl;

namespace SilentHunter.FileFormats.DependencyInjection;

public sealed class ServiceCollectionTests : IDisposable
{
    private readonly ServiceProvider _services;

    public ServiceCollectionTests()
    {
        _services = new ServiceCollection()
            .AddSilentHunterParsers(_ => { })
            .BuildServiceProvider();
    }

    public void Dispose()
    {
        _services?.Dispose();
    }

    [Theory]
    [InlineData(typeof(DatFile))]
    [InlineData(typeof(ISilentHunterFile<DatChunk>))]
    [InlineData(typeof(SdlFile))]
    [InlineData(typeof(ISilentHunterFile<SoundInfo>))]
    [InlineData(typeof(OffFile))]
    [InlineData(typeof(ISilentHunterFile<OffCharacter>))]
    [InlineData(typeof(ISilentHunterFile))]
    public void AddSilentHunterParsers_should_not_register_file_services(Type serviceType)
    {
        // Act
        object? instance = _services.GetService(serviceType);

        // Assert
        instance.Should().BeNull();
    }

    [Fact]
    public void It_should_resolve_file_instance_through_fileFactory()
    {
        IFileFactory sut = _services.GetRequiredService<IFileFactory>();

        // Act
        using DatFile file1 = sut.CreateFile<DatFile>();
        using DatFile file2 = sut.CreateFile<DatFile>();

        // Assert
        file1.Should().NotBeNull();
        file2.Should().NotBeNull();
        file1.Should().NotBeSameAs(file2);
    }

    [Fact]
    public void CreateFileOf_should_create_all_supported_file_instances()
    {
        IFileFactory sut = _services.GetRequiredService<IFileFactory>();

        // Act
        using DatFile datFile = (DatFile)sut.CreateFileOf<DatChunk>();
        ISilentHunterFile<SoundInfo> sdlFile = sut.CreateFileOf<SoundInfo>();
        ISilentHunterFile<OffCharacter> offFile = sut.CreateFileOf<OffCharacter>();

        // Assert
        datFile.Should().BeOfType<DatFile>();
        sdlFile.Should().BeOfType<SdlFile>();
        offFile.Should().BeOfType<OffFile>();
    }

    [Fact]
    public async Task Services_Disposal_should_not_dispose_fileFactory_created_files()
    {
        IFileFactory sut = _services.GetRequiredService<IFileFactory>();
        using DatFile file = sut.CreateFile<DatFile>();

        // Act
        await _services.DisposeAsync();
        // ReSharper disable once AccessToDisposedClosure
        Func<Task> act = () => file.LoadAsync(Stream.Null);

        // Assert
        await act.Should().NotThrowAsync<ObjectDisposedException>();
    }
}
