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
| Method | Job                               | Runtime            | Arguments                   | Operation | Mean      | Error     | StdDev    | Median    | Ratio | RatioSD | Gen0     | Gen1     | Gen2     | Allocated | Alloc Ratio |
|------- |---------------------------------- |------------------- |---------------------------- |---------- |----------:|----------:|----------:|----------:|------:|--------:|---------:|---------:|---------:|----------:|------------:|
| **Run**    | **Current source .NET 10**            | **.NET 10.0**          | **/p:FileFormatsVersion=**      | **Load**      | **13.343 ms** | **0.0692 ms** | **0.1015 ms** | **13.320 ms** |  **0.55** |    **0.02** | **937.5000** | **593.7500** | **281.2500** |    **8.6 MB** |        **0.97** |
| Run    | Current source .NET Framework 4.8 | .NET Framework 4.8 | /p:FileFormatsVersion=      | Load      | 24.243 ms | 0.2188 ms | 0.3137 ms | 24.102 ms |  0.99 |    0.03 | 937.5000 | 562.5000 | 281.2500 |   8.69 MB |        0.98 |
| Run    | NuGet 2.3.0 .NET 10               | .NET 10.0          | /p:FileFormatsVersion=2.3.0 | Load      | 12.486 ms | 0.0851 ms | 0.1221 ms | 12.490 ms |  0.51 |    0.02 | 843.7500 | 468.7500 | 187.5000 |   8.79 MB |        0.99 |
| Run    | NuGet 2.3.0 .NET Framework 4.8    | .NET Framework 4.8 | /p:FileFormatsVersion=2.3.0 | Load      | 24.474 ms | 0.5069 ms | 0.7431 ms | 24.552 ms |  1.00 |    0.04 | 843.7500 | 437.5000 | 156.2500 |   8.88 MB |        1.00 |
|        |                                   |                    |                             |           |           |           |           |           |       |         |          |          |          |           |             |
| **Run**    | **Current source .NET 10**            | **.NET 10.0**          | **/p:FileFormatsVersion=**      | **Save**      |  **9.053 ms** | **0.1169 ms** | **0.1713 ms** |  **9.038 ms** |  **0.47** |    **0.10** | **968.7500** | **515.6250** | **500.0000** |   **22.6 MB** |        **1.00** |
| Run    | Current source .NET Framework 4.8 | .NET Framework 4.8 | /p:FileFormatsVersion=      | Save      | 16.844 ms | 0.1544 ms | 0.2214 ms | 16.797 ms |  0.88 |    0.19 | 968.7500 | 531.2500 | 500.0000 |  22.64 MB |        1.00 |
| Run    | NuGet 2.3.0 .NET 10               | .NET 10.0          | /p:FileFormatsVersion=2.3.0 | Save      |  9.853 ms | 0.0649 ms | 0.0910 ms |  9.851 ms |  0.51 |    0.11 | 968.7500 | 515.6250 | 500.0000 |   22.6 MB |        1.00 |
| Run    | NuGet 2.3.0 .NET Framework 4.8    | .NET Framework 4.8 | /p:FileFormatsVersion=2.3.0 | Save      | 20.363 ms | 3.7759 ms | 5.5346 ms | 16.811 ms |  1.06 |    0.37 | 968.7500 | 531.2500 | 500.0000 |  22.64 MB |        1.00 |
