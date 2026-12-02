using System.Text.Json;
using System.Text.Json.Serialization;

namespace SilentHunter.Controllers.Compiler.BuildCache;

internal sealed class SystemTextJsonCompilerBuildCacheSerializer : ICompilerBuildCacheSerializer
{
    private readonly JsonSerializerOptions _options = new()
    {
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        WriteIndented = true
    };

    public void Serialize(Stream stream, CompilerBuildCache buildCache)
    {
        JsonSerializer.Serialize(stream, buildCache, _options);
    }

    public CompilerBuildCache Deserialize(Stream stream)
    {
        return JsonSerializer.Deserialize<CompilerBuildCache>(stream, _options);
    }
}
