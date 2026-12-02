```

BenchmarkDotNet v0.15.8, Windows 10 (10.0.19045.7846/22H2/2022Update)
Intel Core i7-8700K CPU 3.70GHz (Coffee Lake), 1 CPU, 12 logical and 6 physical cores
.NET SDK 11.0.100
  [Host]                            : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Current source .NET 10            : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  Current source .NET Framework 4.8 : .NET Framework 4.8.1 (4.8.9363.0), X64 RyuJIT VectorSize=256
  NuGet 2.3.0 .NET 10               : .NET 10.0.15 (10.0.15, 10.0.1526.53008), X64 RyuJIT x86-64-v3
  NuGet 2.3.0 .NET Framework 4.8    : .NET Framework 4.8.1 (4.8.9363.0), X64 RyuJIT VectorSize=256

IterationCount=15  LaunchCount=2  WarmupCount=10  

```
| Method | Job                               | Runtime            | Arguments                   | Mean      | Error     | StdDev    | Ratio | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|------- |---------------------------------- |------------------- |---------------------------- |----------:|----------:|----------:|------:|---------:|---------:|---------:|----------:|------------:|
| Run    | Current source .NET 10            | .NET 10.0          | /p:FileFormatsVersion=      |  3.418 ms | 0.0469 ms | 0.0702 ms |  0.30 | 410.1563 | 175.7813 |  82.0313 |   2.23 MB |        0.95 |
| Run    | Current source .NET Framework 4.8 | .NET Framework 4.8 | /p:FileFormatsVersion=      | 10.537 ms | 0.0846 ms | 0.1266 ms |  0.94 | 343.7500 | 171.8750 |  78.1250 |   2.24 MB |        0.95 |
| Run    | NuGet 2.3.0 .NET 10               | .NET 10.0          | /p:FileFormatsVersion=2.3.0 |  3.404 ms | 0.0307 ms | 0.0449 ms |  0.30 | 355.4688 | 230.4688 | 117.1875 |   2.34 MB |        1.00 |
| Run    | NuGet 2.3.0 .NET Framework 4.8    | .NET Framework 4.8 | /p:FileFormatsVersion=2.3.0 | 11.265 ms | 0.0723 ms | 0.1060 ms |  1.00 | 343.7500 | 187.5000 | 109.3750 |   2.35 MB |        1.00 |
