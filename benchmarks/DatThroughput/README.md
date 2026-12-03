# DAT throughput benchmarks

This BenchmarkDotNet runner compares the current `SilentHunter.FileFormats` source with the published NuGet `2.3.0` package on both .NET Framework 4.8 and .NET 10 in one run. It includes a DAT load/save benchmark (load and save are separate parameter cases) and a focused model-chunk deserialization benchmark for the larger model at chunk index 2. The .NET Framework 4.8 NuGet `2.3.0` job is the baseline; the other three jobs are compared against it. Both benchmark classes enable `MemoryDiagnoser` and export BenchmarkDotNet's built-in GitHub Markdown report, whose job and runtime columns identify each target.

The jobs use `Job.MediumRun`. DAT load/save uses in-memory streams, strips the fixture's trailing 12-byte S3D settings chunk, and leaves controller data lazy and unparsed. Global setup checks the expected chunk count, output bytes/hash, and model payload round trip before timings are collected. DAT integration tests separately verify the normals-bearing model at index 96 is parsed and preserves its normals through save/reload.

## Interactive selection

Run the commands from `benchmarks\DatThroughput`. Launch the runner on `net10.0`; its configuration also runs the .NET Framework 4.8 jobs. BenchmarkDotNet uses the current working directory for its artifacts, so this places reports under `benchmarks\DatThroughput\BenchmarkDotNet.Artifacts`.

Run without BenchmarkDotNet arguments to open its built-in benchmark picker:

```cmd
cd /d benchmarks\DatThroughput
dotnet run --project DatThroughput.csproj --configuration Release --framework net10.0
```

The host must be `net10.0` for this combined run; BenchmarkDotNet launches both configured runtimes from it.

## Select with CLI arguments

Pass standard BenchmarkDotNet CLI arguments after `--` to bypass the picker. For example, run only DAT load/save, only the model benchmark, or both:

```cmd
dotnet run --project DatThroughput.csproj --configuration Release --framework net10.0 -- --filter *DatFileBenchmarks*
dotnet run --project DatThroughput.csproj --configuration Release --framework net10.0 -- --filter *ModelChunkBenchmarks*
dotnet run --project DatThroughput.csproj --configuration Release --framework net10.0 -- --filter *
```

Use `-- --list flat` to list benchmark methods. BenchmarkDotNet writes the Markdown report and other result artifacts under `BenchmarkDotNet.Artifacts\results` in the benchmark folder. The report includes time, baseline ratios, and allocated bytes/GC counts.

The `FileFormatsVersion` MSBuild property selects the implementation for each job. Its default is empty, which includes the current source project reference; any non-empty value includes the NuGet package at that version. The report's baseline ratio is anchored to NuGet `2.3.0` on .NET Framework 4.8, while each job's runtime is shown separately. Users should not run separate commands for the implementations or target frameworks.

## Current fixture revision

The public fixture `DatFileTest.dat` has SHA-256 `D095426E2847DA01DA9B3C39E39A0A2893A25BD33DF149E00DE77DEFC8BDAA28` and is 5,469,541 bytes. After removing its 12-byte trailer, the 5,469,529-byte DAT loads as 111 chunks; its round-trip output is 5,469,458 bytes with SHA-256 `15E635D56385512CACB2E0BEAE7B1813E0B4D126E7A03231AAE77895A481815F`. The model at index 96 contains 1,338 normals; the DAT integration round-trip test verifies that it remains parsed as `ModelChunk` and preserves its normals after save/reload.

## Historical custom-runner results

These are retained as provenance from the previous hand-written runner and are not BenchmarkDotNet measurements. On .NET Framework 4.8.9363.0 / Windows 10.0.19045, using 5 warmups and 7 batches of 10 operations:

| Implementation | Load (ms/op) | Save (ms/op) |
| --- | ---: | ---: |
| NuGet `2.3.0` | 19.90 (19.76–20.16) | 11.01 (10.82–11.20) |
| Current source (`239bfb8`) | 24.45 (20.78–25.48) | 11.32 (11.14–12.34) |

Both versions loaded 101 chunks and emitted 5,404,012 bytes with matching SHA-256 `2E66ADE853A10AF4DEA7C788B8A36953FE20FE8DFEFD1D593DF78036F8AA355C`. Current source was 22.9% slower to load and 2.8% slower to save; save ranges overlapped.

For focused index-2 model parsing, both versions used the same 566,846-byte payload (SHA-256 `0BBB0DC6C7374594865873DA0FCFF1583226E69AB313C79B7086198CE348E4AD`), containing 13,327 vertices, 11,646 faces, 3 UV maps, and no normals. The old custom runner measured 9.93 ms/op for NuGet `2.3.0` and 9.98 ms/op for current source, with overlapping ranges.
