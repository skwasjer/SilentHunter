using BenchmarkDotNet.Attributes;
using Microsoft.Extensions.DependencyInjection;
using SilentHunter.FileFormats;
using SilentHunter.FileFormats.Dat;
using SilentHunter.FileFormats.Dat.Chunks;

[Config(typeof(DatThroughputConfig))]
[MemoryDiagnoser]
[MarkdownExporter]
public class ModelChunkBenchmarks
{
    private byte[] _payload = Array.Empty<byte>();

    [GlobalSetup]
    public async Task SetupAsync()
    {
        byte[] sourceData = BenchmarkData.ReadDatSource();
        using ServiceProvider serviceProvider = BenchmarkData.CreateServiceProvider();
        IFileFactory fileFactory = serviceProvider.GetRequiredService<IFileFactory>();
        using var input = new MemoryStream(sourceData, writable: false);
        using DatFile datFile = fileFactory.CreateFile<DatFile>();
        await datFile.LoadAsync(input);

        if (datFile.Chunks.Count != BenchmarkData.ExpectedChunkCount ||
            datFile.Chunks[BenchmarkData.ModelChunkIndex] is not ModelChunk modelChunk)
        {
            throw new InvalidDataException($"The expected model chunk is not present at DAT chunk index {BenchmarkData.ModelChunkIndex}.");
        }

        using var payloadStream = new MemoryStream();
        await modelChunk.SerializeAsync(payloadStream, includeHeader: false);
        _payload = payloadStream.ToArray();
        if (_payload.Length != BenchmarkData.ExpectedModelPayloadLength ||
            BenchmarkData.ComputeSha256(_payload) != BenchmarkData.ExpectedModelPayloadSha256)
        {
            throw new InvalidDataException("The model payload does not match the recorded fixture payload.");
        }

        using var verificationInput = new MemoryStream(_payload, writable: false);
        var parsedModel = new ModelChunk();
        await parsedModel.DeserializeAsync(verificationInput, includeHeader: false);
        using var verificationOutput = new MemoryStream();
        await parsedModel.SerializeAsync(verificationOutput, includeHeader: false);
        if (!_payload.SequenceEqual(verificationOutput.ToArray()))
        {
            throw new InvalidDataException("The selected model chunk did not round-trip to identical bytes.");
        }
    }

    [Benchmark]
    public async Task Run()
    {
        using var input = new MemoryStream(_payload, writable: false);
        var modelChunk = new ModelChunk();
        await modelChunk.DeserializeAsync(input, includeHeader: false);
        if (input.Position != input.Length)
        {
            throw new InvalidDataException("The model chunk payload was not fully consumed.");
        }
    }
}