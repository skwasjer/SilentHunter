using System.Globalization;
using BenchmarkDotNet.Running;

internal static class Program
{
    public static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
        BenchmarkSwitcher.FromAssembly(typeof(Program).Assembly).Run(args);
    }
}