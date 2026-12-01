using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using SilentHunter.FileFormats.Dat;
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
    [InlineData(typeof(DatFile), typeof(DatFile))]
    [InlineData(typeof(SdlFile), typeof(SdlFile))]
    [InlineData(typeof(OffFile), typeof(OffFile))]
    public void It_should_resolve_file_instance(Type serviceType, Type implementationType)
    {
        // Act
        object instance = _services.GetService(serviceType);

        // Assert
        instance.Should()
            .NotBeNull()
            .And.BeAssignableTo<ISilentHunterFile>()
            .And.BeOfType(implementationType);
    }

    [Fact]
    public async Task Services_Disposal_should_dispose_container_tracked_datFiles()
    {
        using DatFile file = _services.GetRequiredService<DatFile>();

        // Act
        await _services.DisposeAsync();
        // ReSharper disable once AccessToDisposedClosure
        Func<Task> act = () => file.LoadAsync(Stream.Null);

        // Assert
        await act.Should().ThrowAsync<ObjectDisposedException>();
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
