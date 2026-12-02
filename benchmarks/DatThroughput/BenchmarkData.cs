using System.Reflection;
using System.Security.Cryptography;
using Microsoft.Extensions.DependencyInjection;
using SilentHunter.FileFormats.DependencyInjection;

internal static class BenchmarkData
{
    private const int S3DSettingsChunkLength = 12;

    public const int ModelChunkIndex = 2;
    public const int ExpectedChunkCount = 111;
    public const int ExpectedOutputLength = 5_469_458;
    public const string ExpectedOutputSha256 = "15E635D56385512CACB2E0BEAE7B1813E0B4D126E7A03231AAE77895A481815F";
    public const int ExpectedModelPayloadLength = 566_846;
    public const string ExpectedModelPayloadSha256 = "0BBB0DC6C7374594865873DA0FCFF1583226E69AB313C79B7086198CE348E4AD";

    public static byte[] ReadDatSource()
    {
        DirectoryInfo repositoryRoot = FindRepositoryRoot();
        string fixturePath = Path.Combine(repositoryRoot.FullName, "test", "SilentHunter.FileFormats.Tests", "Dat", "DatFileTest.dat");
        byte[] sourceData = File.ReadAllBytes(fixturePath);
        if (sourceData.Length <= S3DSettingsChunkLength)
        {
            throw new InvalidDataException("The input DAT is too short to contain its S3D settings chunk.");
        }

        Array.Resize(ref sourceData, sourceData.Length - S3DSettingsChunkLength);
        return sourceData;
    }

    public static ServiceProvider CreateServiceProvider()
    {
        return new ServiceCollection()
            .AddSilentHunterParsers(configurer => configurer.Controllers.FromAssembly(Assembly.GetExecutingAssembly()))
            .BuildServiceProvider();
    }

    public static string ComputeSha256(byte[] data)
    {
        using SHA256 sha256 = SHA256.Create();
        return BitConverter.ToString(sha256.ComputeHash(data)).Replace("-", string.Empty);
    }

    private static DirectoryInfo FindRepositoryRoot()
    {
        string[] startPaths = { Environment.CurrentDirectory, AppContext.BaseDirectory };
        foreach (string startPath in startPaths)
        {
            DirectoryInfo directory = new DirectoryInfo(startPath);
            while (directory != null)
            {
                if (File.Exists(Path.Combine(directory.FullName, "SilentHunter.sln")))
                {
                    return directory;
                }

                directory = directory.Parent;
            }
        }

        throw new DirectoryNotFoundException("Could not locate the repository root containing SilentHunter.sln.");
    }
}