using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using SilentHunter.FileFormats;
using SilentHunter.FileFormats.Dat;

[Config(typeof(DatThroughputConfig))]
[MemoryDiagnoser]
[MarkdownExporter]
public class DatFileBenchmarks
{
    [Params(DatOperation.Load, DatOperation.Save)]
    public DatOperation Operation;

    private byte[] _sourceData = Array.Empty<byte>();
    private ServiceProvider _serviceProvider = null!;
    private IFileFactory _fileFactory = null!;
    private DatFile _sourceDatFile = null!;

    [GlobalSetup]
    public async Task SetupAsync()
    {
        _sourceData = BenchmarkData.ReadDatSource();
        _serviceProvider = BenchmarkData.CreateServiceProvider();
        _fileFactory = _serviceProvider.GetRequiredService<IFileFactory>();

        using (var input = new MemoryStream(_sourceData, writable: false))
        {
            _sourceDatFile = _fileFactory.CreateFile<DatFile>();
            await _sourceDatFile.LoadAsync(input);
        }

        if (_sourceDatFile.Chunks.Count != BenchmarkData.ExpectedChunkCount)
        {
            throw new InvalidDataException($"Expected {BenchmarkData.ExpectedChunkCount} chunks, but loaded {_sourceDatFile.Chunks.Count}.");
        }

        using var output = new MemoryStream();
        await _sourceDatFile.SaveAsync(output);
        byte[] outputBytes = output.ToArray();
        if (outputBytes.Length != BenchmarkData.ExpectedOutputLength ||
            BenchmarkData.ComputeSha256(outputBytes) != BenchmarkData.ExpectedOutputSha256)
        {
            throw new InvalidDataException("The DAT round-trip output does not match the recorded fixture output.");
        }
    }

    [Benchmark]
    public async Task Run()
    {
        if (Operation == DatOperation.Load)
        {
            using var input = new MemoryStream(_sourceData, writable: false);
            using DatFile loadedDatFile = _fileFactory.CreateFile<DatFile>();
            await loadedDatFile.LoadAsync(input);
            if (loadedDatFile.Chunks.Count != BenchmarkData.ExpectedChunkCount)
            {
                throw new InvalidDataException("The DAT load returned an unexpected chunk count.");
            }

            return;
        }

        using var output = new MemoryStream();
        await _sourceDatFile.SaveAsync(output);
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        _sourceDatFile?.Dispose();
        _serviceProvider?.Dispose();
    }
}

public enum DatOperation
{
    Load,
    Save
}