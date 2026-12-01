using System.Numerics;
using SilentHunter.FileFormats.Extensions;
using SilentHunter.FileFormats.IO;

namespace SilentHunter.FileFormats.Dat.Chunks.Partial;
#if DEBUG
/// <summary>
/// </summary>
/// <remarks>
/// Probably not the best name for this chunk. Also, not even sure if its actually what it is.
/// </remarks>
public sealed class WorldTransformChunk : DatChunk
{
    /// <summary>
    /// Initializes a new instance of the <see cref="WorldTransformChunk" />.
    /// </summary>
    public WorldTransformChunk()
        : base(DatFile.Magics.WorldTransform)
    {
    }

    private Vector3 _worldTranslation, _worldRotation;

    /// <summary>
    /// Gets the transform based on <see cref="Rotation" /> and <see cref="Translation" />.
    /// </summary>
    public Matrix4x4 Transform { get; private set; }

    /// <summary>
    /// Gets or sets the world rotation?
    /// </summary>
    public Vector3 Rotation
    {
        get => _worldRotation;
        set
        {
            _worldRotation = value;
            UpdateMatrix();
        }
    }

    /// <summary>
    /// Gets or sets the world translation?
    /// </summary>
    public Vector3 Translation
    {
        get => _worldTranslation;
        set
        {
            _worldTranslation = value;
            UpdateMatrix();
        }
    }

    private void UpdateMatrix()
    {
        var m = Matrix4x4.CreateRotationX(-_worldRotation.X);
        m *= Matrix4x4.CreateRotationY(-_worldRotation.Y);
        m *= Matrix4x4.CreateRotationZ(-_worldRotation.Z);
        m *= Matrix4x4.CreateTranslation(_worldTranslation);

        Transform = m;
    }

    /// <inheritdoc />
    protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true);

        _worldTranslation = await reader.ReadStructAsync<Vector3>(cancellationToken).ConfigureAwait(false);
        _worldRotation = await reader.ReadStructAsync<Vector3>(cancellationToken).ConfigureAwait(false);
        UpdateMatrix();
    }

    /// <inheritdoc />
    protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
    {
        using var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true);

        await writer.WriteStructAsync(_worldTranslation, cancellationToken).ConfigureAwait(false);
        await writer.WriteStructAsync(_worldRotation, cancellationToken).ConfigureAwait(false);
    }
}
#endif
