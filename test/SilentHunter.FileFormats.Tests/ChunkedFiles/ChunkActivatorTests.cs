using Microsoft.Extensions.DependencyInjection;

namespace SilentHunter.FileFormats.ChunkedFiles;

public sealed class ChunkActivatorTests
{
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Create_should_prefer_parameterless_constructor_when_available(bool useDependencyInjection)
    {
        using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
        IChunkActivator sut = CreateActivator(useDependencyInjection, serviceProvider);

        var chunk = (ParameterlessAndMagicChunk)sut.Create(typeof(ParameterlessAndMagicChunk), 42);

        chunk.ConstructorUsed.Should().Be("parameterless");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Create_should_fall_back_to_magic_constructor(bool useDependencyInjection)
    {
        using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
        IChunkActivator sut = CreateActivator(useDependencyInjection, serviceProvider);

        var chunk = (MagicOnlyChunk)sut.Create(typeof(MagicOnlyChunk), 42);

        chunk.Magic.Should().Be(42);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Create_should_match_compatible_magic_constructor_parameter(bool useDependencyInjection)
    {
        using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
        IChunkActivator sut = CreateActivator(useDependencyInjection, serviceProvider);

        var chunk = (ObjectMagicChunk)sut.Create(typeof(ObjectMagicChunk), 42);

        chunk.Magic.Should().Be(42);
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Create_should_allow_null_magic_when_parameterless_constructor_is_available(bool useDependencyInjection)
    {
        using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
        IChunkActivator sut = CreateActivator(useDependencyInjection, serviceProvider);

        var chunk = (ParameterlessAndMagicChunk)sut.Create(typeof(ParameterlessAndMagicChunk), null!);

        chunk.ConstructorUsed.Should().Be("parameterless");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void Create_should_throw_when_no_usable_constructor_is_available(bool useDependencyInjection)
    {
        using ServiceProvider serviceProvider = new ServiceCollection().BuildServiceProvider();
        IChunkActivator sut = CreateActivator(useDependencyInjection, serviceProvider);

        Action act = () => sut.Create(typeof(DependencyRequiredChunk), 42);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void DependencyInjectionChunkActivator_should_resolve_registered_dependencies()
    {
        var dependency = new Dependency();
        using ServiceProvider serviceProvider = new ServiceCollection()
            .AddSingleton(dependency)
            .BuildServiceProvider();
        var sut = new DependencyInjectionChunkActivator(serviceProvider);

        var chunk = (DependencyRequiredChunk)sut.Create(typeof(DependencyRequiredChunk), 42);

        chunk.Dependency.Should().BeSameAs(dependency);
    }

    private static IChunkActivator CreateActivator(bool useDependencyInjection, IServiceProvider serviceProvider)
    {
        return useDependencyInjection
            ? new DependencyInjectionChunkActivator(serviceProvider)
            : new ChunkActivator();
    }

    public sealed class ParameterlessAndMagicChunk : Chunk<int>
    {
        public ParameterlessAndMagicChunk() : base(0)
        {
            ConstructorUsed = "parameterless";
        }

        public ParameterlessAndMagicChunk(int magic) : base(magic)
        {
            ConstructorUsed = "magic";
        }

        public string ConstructorUsed { get; }
    }

    public sealed class MagicOnlyChunk(int magic) : Chunk<int>(magic);

    public sealed class ObjectMagicChunk(object magic) : Chunk<object>(magic);

    public sealed class DependencyRequiredChunk(Dependency dependency) : Chunk<int>(0)
    {
        public Dependency Dependency { get; } = dependency;
    }

    public sealed class Dependency;
}