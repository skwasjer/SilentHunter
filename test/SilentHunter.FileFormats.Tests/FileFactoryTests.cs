#nullable enable
using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.IO;
using System.Threading.Tasks;
using SilentHunter.FileFormats.ChunkedFiles;
using SilentHunter.FileFormats.Dat.Chunks;
using static SilentHunter.FileFormats.Dat.DatFile;

namespace SilentHunter.FileFormats;

public sealed class FileFactoryTests
{
    private readonly FileFactory _sut;
    private readonly IServiceProvider _services;

    public FileFactoryTests()
    {
        _services = Substitute.For<IServiceProvider>();

        _sut = new FileFactory(_services);
    }

    [Fact]
    public void Ctor_throws_when_services_is_null()
    {
        IServiceProvider? services = null;

        // Act
        Func<FileFactory> act = () => new FileFactory(services!);

        // Assert
        act.Should()
            .Throw<ArgumentNullException>()
            .WithParameterName(nameof(services));
    }

    [Fact]
    public void CreateFile_should_return_unique_instance()
    {
        // Act
        TestFile newFile1 = _sut.CreateFile<TestFile>();
        TestFile newFile2 = _sut.CreateFile<TestFile>();

        // Assert
        newFile1.Should().NotBeNull();
        newFile2.Should().NotBeNull();
        newFile1.Should().NotBeSameAs(newFile2);
    }

    [Fact]
    public void CreateFile_should_return_instance_with_resolved_dependency()
    {
        var dep = new Dependency();
        _services.GetService(typeof(Dependency)).Returns(dep);

        // Act
        TestFileWithDependency newFile = _sut.CreateFile<TestFileWithDependency>();

        // Assert
        newFile.Should().NotBeNull();
        newFile.Dependency.Should().BeSameAs(dep);
        _services.Received(1).GetService(typeof(Dependency));
    }

    [Fact]
    public void CreateFileOf_should_throw_when_itemType_is_unregistered()
    {
        // Act
        Func<ISilentHunterFile<TestItem>> act = _sut.CreateFileOf<TestItem>;

        // Assert
        act.Should()
            .Throw<InvalidOperationException>()
            .WithMessage("Unsupported item type.");
    }

    [Fact]
    public void CreateFileOf_Dat_should_return_instance_of_registered_type()
    {
        _services.GetService(typeof(IChunkResolver<Magics>)).Returns(Substitute.For<IChunkResolver<Magics>>());
        _services.GetService(typeof(IChunkActivator)).Returns(Substitute.For<IChunkActivator>());

        // Act
        ISilentHunterFile<DatChunk> newFile1 = _sut.CreateFileOf<DatChunk>();
        ISilentHunterFile<DatChunk> newFile2 = _sut.CreateFileOf<DatChunk>();

        // Assert
        newFile1.Should().NotBeNull();
        newFile2.Should().NotBeNull();
        newFile1.Should().NotBeSameAs(newFile2);

        _services.Received(2).GetService(typeof(IChunkResolver<Magics>));
        _services.Received(2).GetService(typeof(IChunkActivator));
    }

    [SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
    [SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
    internal sealed class TestItem;

    [SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
    [SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
    internal class TestFile : ISilentHunterFile<TestItem>
    {
        public Task LoadAsync(Stream stream, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public Task SaveAsync(Stream stream, CancellationToken cancellationToken)
        {
            throw new NotImplementedException();
        }

        public IList<TestItem> Items { get; } = [];
    }

    [SuppressMessage("ReSharper", "MemberCanBePrivate.Global")]
    [SuppressMessage("ReSharper", "ClassNeverInstantiated.Global")]
    internal class TestFileWithDependency(Dependency dependency) : TestFile
    {
        public Dependency Dependency { get; } = dependency;
    }

    internal class Dependency;
}
