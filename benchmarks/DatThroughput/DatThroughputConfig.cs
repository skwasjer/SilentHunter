using BenchmarkDotNet.Configs;
using BenchmarkDotNet.Environments;
using BenchmarkDotNet.Jobs;

internal sealed class DatThroughputConfig : ManualConfig
{
    public DatThroughputConfig()
    {
        AddJob(Job.MediumRun
            .WithId("NuGet 2.3.0 .NET Framework 4.8")
            .WithRuntime(ClrRuntime.Net48)
            .WithMsBuildArguments("/p:FileFormatsVersion=2.3.0")
            .AsBaseline());
        AddJob(Job.MediumRun
            .WithId("Current source .NET Framework 4.8")
            .WithRuntime(ClrRuntime.Net48)
            .WithMsBuildArguments("/p:FileFormatsVersion="));
        AddJob(Job.MediumRun
            .WithId("NuGet 2.3.0 .NET 10")
            .WithRuntime(CoreRuntime.Core10_0)
            .WithMsBuildArguments("/p:FileFormatsVersion=2.3.0"));
        AddJob(Job.MediumRun
            .WithId("Current source .NET 10")
            .WithRuntime(CoreRuntime.Core10_0)
            .WithMsBuildArguments("/p:FileFormatsVersion="));
    }
}