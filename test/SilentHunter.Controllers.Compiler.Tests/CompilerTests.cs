using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Abstractions;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using SilentHunter.Testing.FluentAssertions;
using Testably.Abstractions.Testing;

namespace SilentHunter.Controllers.Compiler.Tests;

public abstract class CompilerTests<TCompiler> : IAsyncLifetime
    where TCompiler : ICSharpCompiler
{
    protected readonly string[] _typesToCompile = ["Foo", "Bar"];

    private static readonly string TargetDllFile = $"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}output.dll";
    protected ICSharpCompiler _sut;
    protected readonly Dictionary<string, string> _fakeSourceFiles;
    private readonly MockFileSystem _fileSystem;

    protected CompilerTests()
    {
        _fileSystem = new MockFileSystem();

        _fakeSourceFiles = new Dictionary<string, string>();
        foreach (string typeName in _typesToCompile)
        {
            string fn = $"{Path.DirectorySeparatorChar}src{Path.DirectorySeparatorChar}Fake{Path.DirectorySeparatorChar}{typeName}.cs";
            string contents = $"public class {typeName} {{ }}";
            _fakeSourceFiles.Add(fn, contents);
            _fileSystem.Directory.CreateDirectory(Path.GetDirectoryName(fn)!);
            _fileSystem.File.WriteAllText(fn, contents);
        }
    }

    public virtual ValueTask InitializeAsync()
    {
        _sut = CreateSubject(_fileSystem);
        return default;
    }

    public virtual ValueTask DisposeAsync()
    {
        // ReSharper disable once SuspiciousTypeConversion.Global - justification: our CSharpCompiler implements it
        (_sut as IDisposable)?.Dispose();
        return default;
    }

    private static TCompiler CreateSubject(IFileSystem fileSystem)
    {
        return (TCompiler)(Activator.CreateInstance(
            typeof(TCompiler),
            BindingFlags.Instance | BindingFlags.NonPublic,
            null,
            [fileSystem],
            null) ?? throw new InvalidOperationException($"Could not create {typeof(TCompiler)}."));
    }

    [Fact]
    public void Given_null_file_names_when_compiling_should_throw()
    {
        // Act
        Action act = () => _sut.CompileCode(null, new CompilerOptions());

        // Assert
        act.Should()
            .Throw<ArgumentNullException>()
            .WithParamName("fileNames");
    }

    [Fact]
    public void Given_null_options_when_compiling_should_throw()
    {
        // Act
        Action act = () => _sut.CompileCode(new List<string>(), null);

        // Assert
        act.Should()
            .Throw<ArgumentNullException>()
            .WithParamName("options");
    }

    [Fact]
    public void Given_no_file_names_when_compiling_should_throw()
    {
        // Act
        Action act = () => _sut.CompileCode(new List<string>(), new CompilerOptions());

        // Assert
        act.Should()
            .Throw<ArgumentOutOfRangeException>()
            .WithParamName("fileNames");
    }

    [Fact]
    public void Given_outputDir_does_not_exist_when_compiling_should_create_dir()
    {
        Action act = () =>
            _sut.CompileCode(_fakeSourceFiles.Keys, new CompilerOptions { OutputFile = TargetDllFile });

        act.Should().NotThrow<DirectoryNotFoundException>();
    }

#if NETCOREAPP
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public void Given_valid_source_files_and_options_when_compiling_should_build_assembly(bool loadAssemblyImmediately)
    {
        var compilerOptions = new CompilerOptions
        {
            ReferencedAssemblies = GetReferencedAssemblies(),
            OutputFile = TargetDllFile,
            IgnoreCompilerErrors = ["CS0042"]
        };

        // Act
        // ReSharper disable once RedundantArgumentDefaultValue
        Assembly result = _sut.CompileCode(_fakeSourceFiles.Keys, compilerOptions, loadAssemblyImmediately);

        // Assert
        _fileSystem.File.Exists(TargetDllFile).Should().BeTrue("an assembly DLL should be generated");
        byte[] targetDllFileData = _fileSystem.File.ReadAllBytes(TargetDllFile);
        targetDllFileData.Should().NotBeEmpty("the assembly DLL contains IL");

        string pdbFile = _fileSystem.Path.Combine(_fileSystem.Path.GetDirectoryName(TargetDllFile)!, _fileSystem.Path.GetFileNameWithoutExtension(TargetDllFile) + ".pdb");
        _fileSystem.File.Exists(pdbFile).Should().BeTrue("a PDB should be generated");
        _fileSystem.File.ReadAllBytes(pdbFile).Should().NotBeEmpty("a PDB cannot be empty");

        if (loadAssemblyImmediately)
        {
            result.Should().NotBeNull("'loadAssembly' was set to true");
        }
        else
        {
            result.Should().BeNull("'loadAssembly' was set to false");

            Func<Assembly> tryAssembly = () => Assembly.Load(targetDllFileData);
            result = tryAssembly.Should().NotThrow("the assembly should successfully be loaded").Which;
        }

        result.GetName().Name.Should().Be("output");
        result.ExportedTypes.Should().Contain(t => _typesToCompile.Contains(t.Name));
    }
#endif

    [Fact]
    public void Given_source_file_has_syntax_error_when_compiling_should_throw()
    {
        var compilerOptions = new CompilerOptions { ReferencedAssemblies = GetReferencedAssemblies(), OutputFile = TargetDllFile };

        // Replace contents of first file with invalid source code.
        _fileSystem.File.WriteAllText(_fakeSourceFiles.First().Key, "Invalid C# code");

        _fileSystem.File.Exists(TargetDllFile).Should().BeFalse("before compiling the target DLL assembly should not exist");

        // Act
        Action act = () => _sut.CompileCode(_fakeSourceFiles.Keys, compilerOptions);

        // Assert
        act.Should().Throw<CompileException>();

        if (_fileSystem.File.Exists(TargetDllFile))
        {
            byte[] targetFileData = _fileSystem.File.ReadAllBytes(TargetDllFile);
            targetFileData.Should().BeEmpty("the target DLL should have data");
        }
    }

    protected abstract List<string> GetReferencedAssemblies();
}
