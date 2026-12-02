using System.Diagnostics.CodeAnalysis;
using System.Text;
using System.Text.Json;
using Testably.Abstractions.Testing;

namespace SilentHunter.Controllers.Compiler.BuildCache;

public class CompilerBuildCacheSerializerTests
{
    private const string NewtonsoftJsonFixture = """
        {
          "version": "1.2.3",
          "buildConfiguration": "debug",
          "dependencies": [
            {
              "name": "System.Runtime.dll",
              "lastModified": "2023-01-02T03:04:05Z",
              "length": 12345
            },
            {
              "name": "System.dll"
            }
          ],
          "sourceFiles": [
            {
              "name": "Controllers/Alpha.cs",
              "lastModified": "2023-02-03T04:05:06Z",
              "length": 456
            },
            {
              "name": "Controllers/Legacy.cs",
              "length": 42
            }
          ]
        }
        """;

    [Fact]
    public void Deserialize_should_read_legacy_cache_fixture()
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(NewtonsoftJsonFixture));

        // Act
        CompilerBuildCache cache = new SystemTextJsonCompilerBuildCacheSerializer().Deserialize(stream);

        // Assert
        cache.Should().BeEquivalentTo(CreateCache());
    }

    [Fact]
    public void Serialize_should_use_legacy_json_shape_and_omit_null_metadata()
    {
        // Act
        string json = Serialize(new SystemTextJsonCompilerBuildCacheSerializer(), CreateCache());
        using JsonDocument document = JsonDocument.Parse(json);
        JsonElement root = document.RootElement;

        // Assert
        root.GetProperty("version").GetString().Should().Be("1.2.3");
        root.GetProperty("buildConfiguration").GetString().Should().Be("debug");
        json.Should().Contain("\n  \"buildConfiguration\"");
        root.GetProperty("dependencies").GetArrayLength().Should().Be(2);
        root.GetProperty("dependencies")[1].TryGetProperty("lastModified", out _).Should().BeFalse();
        root.GetProperty("dependencies")[1].TryGetProperty("length", out _).Should().BeFalse();
        root.GetProperty("sourceFiles")[1].GetProperty("length").GetInt64().Should().Be(42);
        root.GetProperty("sourceFiles")[1].TryGetProperty("lastModified", out _).Should().BeFalse();
        Deserialize(new SystemTextJsonCompilerBuildCacheSerializer(), json).Should().BeEquivalentTo(CreateCache());
    }

    [Fact]
    public void Newtonsoft_serializer_output_should_match_legacy_fixture_semantically()
    {
        CompilerBuildCache expected = CreateCache();
        var systemTextJsonSerializer = new SystemTextJsonCompilerBuildCacheSerializer();
        string legacyJson = Serialize(new CompilerBuildCacheJsonSerializer(), expected);

        // Act
        CompilerBuildCache cacheFromOutput = Deserialize(systemTextJsonSerializer, legacyJson);
        CompilerBuildCache cacheFromFixture = Deserialize(systemTextJsonSerializer, NewtonsoftJsonFixture);

        // Assert
        cacheFromOutput.Should().BeEquivalentTo(expected);
        cacheFromFixture.Should().BeEquivalentTo(expected);
    }

    [Fact]
    public void Deserialize_should_read_mixed_line_endings_with_both_serializers()
    {
        string mixedLineEndingJson = CreateMixedLineEndingJson();
        CompilerBuildCache expected = CreateCache();

        // Act
        CompilerBuildCache newtonsoftCache = Deserialize(new CompilerBuildCacheJsonSerializer(), mixedLineEndingJson);
        CompilerBuildCache systemTextJsonCache = Deserialize(
            new SystemTextJsonCompilerBuildCacheSerializer(),
            mixedLineEndingJson);

        // Assert
        newtonsoftCache.Should().BeEquivalentTo(expected);
        systemTextJsonCache.Should().BeEquivalentTo(newtonsoftCache);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public void Deserialize_should_throw_for_malformed_json()
    {
        using var stream = new MemoryStream([.. "{ malformed"u8]);

        // Act
        Action act = () => new SystemTextJsonCompilerBuildCacheSerializer().Deserialize(stream);

        // Assert
        act.Should().Throw<JsonException>();
    }

    [Fact]
    public void Compile_should_invoke_compiler_when_cache_is_malformed()
    {
        var fileSystem = new MockFileSystem();
        string controllerDir = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), "controllers");
        string dependencyDir = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), "dependencies");
        string outputFile = fileSystem.Path.Combine(
            fileSystem.Path.GetTempPath(),
            "test",
            "SilentHunter.Controllers",
#if NETFRAMEWORK
            "net472",
#else
            "netstandard2.0",
#endif
            "controller.dll");
        fileSystem.Directory.CreateDirectory(controllerDir);
        fileSystem.File.WriteAllText(fileSystem.Path.Combine(controllerDir, "Controller.cs"), string.Empty);
        fileSystem.Directory.CreateDirectory(dependencyDir);
        fileSystem.File.WriteAllText(fileSystem.Path.Combine(dependencyDir, "SilentHunter.Core.dll"), string.Empty);
        fileSystem.Directory.CreateDirectory(fileSystem.Path.GetDirectoryName(outputFile)!);
        fileSystem.File.WriteAllText(outputFile, string.Empty);
        fileSystem.File.WriteAllText(outputFile + ".cache", "{ malformed");
        var csharpCompiler = Substitute.For<ICSharpCompiler>();
        csharpCompiler
            .CompileCode(Arg.Any<ICollection<string>>(), Arg.Any<CompilerOptions>())
            .Returns(_ => throw new InvalidOperationException("Compilation was requested."));
        var compiler = new ControllerAssemblyCompiler(
            fileSystem,
            new SystemTextJsonCompilerBuildCacheSerializer(),
            csharpCompiler,
            "test",
            controllerDir)
        {
            AssemblyName = "controller",
            DependencySearchDirs = [dependencyDir]
        };

        // Act
        Action act = () => compiler.Compile();

        // Assert
        act.Should().Throw<InvalidOperationException>("a compilation to happen due to malformed build cache")
            .WithMessage("Compilation was requested.");
        csharpCompiler.Received(1).CompileCode(Arg.Any<ICollection<string>>(), Arg.Any<CompilerOptions>());
    }

    private static CompilerBuildCache CreateCache()
    {
        return new CompilerBuildCache
        {
            Version = "1.2.3",
            BuildConfiguration = "debug",
            Dependencies =
            [
                new CacheFileReference
                {
                    Name = "System.Runtime.dll",
                    LastModified = new DateTime(2023, 1, 2, 3, 4, 5, DateTimeKind.Utc),
                    Length = 12345
                },
                new CacheFileReference { Name = "System.dll" }
            ],
            SourceFiles =
            [
                new CacheFileReference
                {
                    Name = "Controllers/Alpha.cs",
                    LastModified = new DateTime(2023, 2, 3, 4, 5, 6, DateTimeKind.Utc),
                    Length = 456
                },
                new CacheFileReference { Name = "Controllers/Legacy.cs", Length = 42 }
            ]
        };
    }

    private static string Serialize(ICompilerBuildCacheSerializer serializer, CompilerBuildCache cache)
    {
        using var stream = new MemoryStream();
        serializer.Serialize(stream, cache);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static CompilerBuildCache Deserialize(ICompilerBuildCacheSerializer serializer, string json)
    {
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        return serializer.Deserialize(stream);
    }

    private static string CreateMixedLineEndingJson()
    {
        string normalizedJson = NewtonsoftJsonFixture.Replace("\r\n", "\n").Replace('\r', '\n');
        string crlfJson = normalizedJson.Replace("\n", "\r\n");
        return crlfJson.Replace(
            "\r\n  \"buildConfiguration\"",
            "\n  \"buildConfiguration\"");
    }
}
