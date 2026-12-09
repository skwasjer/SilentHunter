using System.Collections.ObjectModel;
using System.Reflection;
using SilentHunter.FileFormats.ChunkedFiles;
using SilentHunter.FileFormats.Dat.Chunks;

namespace SilentHunter.FileFormats.Dat;

public sealed class DatChunkResolverTests
{
    [Theory]
    [MemberData(nameof(MagicsWithChunkTypes))]
    public void Resolve_should_return_chunk_type_for_magic_with_implementation(DatFile.Magics magic, Type expectedType)
    {
        var sut = new DatChunkResolver();

        // Act
        Type? resolvedType = sut.Resolve(magic);

        // Assert
        resolvedType.Should().NotBeNull();
        resolvedType.Should().NotBe(typeof(DatChunk));
        typeof(DatChunk).IsAssignableFrom(resolvedType).Should().BeTrue();
        resolvedType.Name.Should().Be($"{magic}Chunk");
        resolvedType.Should().Be(expectedType);
    }

    public static TheoryData<DatFile.Magics, Type> MagicsWithChunkTypes
    {
        get
        {
            var data = new TheoryData<DatFile.Magics, Type>();
            ReadOnlyDictionary<DatFile.Magics, Type> resolvedTypes = DatChunkResolver.LoadTypes(typeof(DatFile).Assembly.DefinedTypes);

            foreach (KeyValuePair<DatFile.Magics, Type> resolvedType in resolvedTypes)
            {
                data.Add(resolvedType.Key, resolvedType.Value);
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(DefinedMagics))]
    public void Resolve_should_return_null_when_defined_magic_is_missing_from_provided_type_map(DatFile.Magics magic)
    {
        var sut = new DatChunkResolver(new Dictionary<DatFile.Magics, Type>());

        // Act
        Type? resolvedType = sut.Resolve(magic);

        // Assert
        resolvedType.Should().BeNull();
    }

    public static TheoryData<DatFile.Magics> DefinedMagics
    {
        get
        {
            var data = new TheoryData<DatFile.Magics>();

            foreach (DatFile.Magics magic in Enum.GetValues(typeof(DatFile.Magics)))
            {
                if (magic != DatFile.Magics.Unknown)
                {
                    data.Add(magic);
                }
            }

            return data;
        }
    }

    [Fact]
    public void Resolve_should_return_null_for_unknown_magic()
    {
        var sut = new DatChunkResolver();

        // Act
        Type? resolvedType = sut.Resolve(DatFile.Magics.Unknown);

        // Assert
        resolvedType.Should().BeNull();
    }

    [Fact]
    public void Resolve_should_return_null_for_undefined_magic_value()
    {
        var sut = new DatChunkResolver(new Dictionary<DatFile.Magics, Type>());

        // Act
        Type? resolvedType = sut.Resolve(0);

        // Assert
        resolvedType.Should().BeNull();
    }

    [Fact]
    public void Resolve_should_use_the_provided_type_map()
    {
        var resolvedTypes = new Dictionary<DatFile.Magics, Type> { [DatFile.Magics.Model] = typeof(LabelChunk) };
        var sut = new DatChunkResolver(resolvedTypes);

        // Act
        Type? resolvedType = sut.Resolve(DatFile.Magics.Model);

        // Assert
        resolvedType.Should().Be(typeof(LabelChunk));
    }

    [Fact]
    public void LoadTypes_should_ignore_chunk_types_that_do_not_derive_from_dat_chunk()
    {
        IEnumerable<TypeInfo> definedTypes = typeof(DatFile).Assembly
            .DefinedTypes
            .Concat([typeof(Foreign.LabelChunk).GetTypeInfo(), typeof(Foreign.UnknownChunk).GetTypeInfo()]);

        // Act
        ReadOnlyDictionary<DatFile.Magics, Type> resolvedTypes = DatChunkResolver.LoadTypes(definedTypes);

        // Assert
        resolvedTypes[DatFile.Magics.Label].Should().Be(typeof(LabelChunk));
        resolvedTypes.Should().NotContainKey(DatFile.Magics.Unknown);
    }

    [Fact]
    public void LoadTypes_should_throw_when_more_than_one_chunk_type_matches_a_magic()
    {
        TypeInfo[] definedTypes =
        [
            typeof(First.ModelChunk).GetTypeInfo(),
            typeof(Second.ModelChunk).GetTypeInfo()
        ];

        // Act
        Action act = () => DatChunkResolver.LoadTypes(definedTypes);

        // Assert
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void LoadTypes_should_throw_when_chunk_type_name_does_not_match_a_magic()
    {
        TypeInfo[] definedTypes = [typeof(Unknown0Chunk).GetTypeInfo()];

        // Act
        Action act = () => DatChunkResolver.LoadTypes(definedTypes);

        // Assert
        act.Should().Throw<InvalidOperationException>();
    }

    private static class Foreign
    {
        public sealed class LabelChunk() : Chunk<DatFile.Magics>(DatFile.Magics.Label);

        public sealed class UnknownChunk() : DatChunk(DatFile.Magics.Unknown);
    }

    private static class First
    {
        public sealed class ModelChunk() : DatChunk(DatFile.Magics.Model);
    }

    private static class Second
    {
        public sealed class ModelChunk() : DatChunk(DatFile.Magics.Model);
    }

    private sealed class Unknown0Chunk() : DatChunk(DatFile.Magics.Unknown);
}
