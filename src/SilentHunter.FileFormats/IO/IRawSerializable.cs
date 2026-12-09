#nullable enable
namespace SilentHunter.FileFormats.IO;

/// <summary>
/// Describes a type that can be (de)serialized directly from a <see cref="Stream" />.
/// </summary>
public interface IRawSerializable
{
    /// <summary>
    /// Deserializes the implemented class from specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task DeserializeAsync(Stream stream, CancellationToken cancellationToken = default);

    /// <summary>
    /// Serializes the implemented class to specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream.</param>
    /// <param name="cancellationToken">The cancellation token.</param>
    public Task SerializeAsync(Stream stream, CancellationToken cancellationToken = default);
}
