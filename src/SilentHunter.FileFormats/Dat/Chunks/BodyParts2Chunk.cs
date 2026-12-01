using SilentHunter.FileFormats.IO;

#if DEBUG

namespace SilentHunter.FileFormats.Dat.Chunks
{
    public sealed class BodyParts2Chunk : DatChunk
    {
        public BodyParts2Chunk()
            : base(DatFile.Magics.BodyParts2)
        {
        }

        /// <summary>
        /// Gets or sets the part id.
        /// </summary>
        public override ulong Id
        {
            get => base.Id;
            set
            {
                if (value > uint.MaxValue)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "The id for this chunk is only 4 bytes in length (UInt32).");
                }

                base.Id = value;
            }
        }

        /// <summary>
        /// Gets or sets the part its parent id.
        /// </summary>
        public override ulong ParentId
        {
            get => base.ParentId;
            set
            {
                if (value > uint.MaxValue)
                {
                    throw new ArgumentOutOfRangeException(nameof(value), "The parent id for this chunk is only 4 bytes in length (UInt32).");
                }

                base.ParentId = value;
            }
        }

        /// <summary>
        /// Gets whether the chunk supports an id field.
        /// </summary>
        public override bool SupportsId { get => true; }

        /// <summary>
        /// Gets whether the chunk supports a parent id field.
        /// </summary>
        public override bool SupportsParentId { get => true; }

        /// <inheritdoc />
        protected override async Task DeserializeAsync(Stream stream, CancellationToken cancellationToken)
        {
            using (var reader = new AsyncBinaryReader(stream, FileEncoding.Default, leaveOpen: true))
            {
                Id = await reader.ReadUInt32Async(cancellationToken).ConfigureAwait(false); // Read an id as an uint.
                ParentId = await reader.ReadUInt32Async(cancellationToken).ConfigureAwait(false); // Read an id as an uint.
            }

            await base.DeserializeAsync(stream, cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        protected override async Task SerializeAsync(Stream stream, CancellationToken cancellationToken)
        {
            using (var writer = new AsyncBinaryWriter(stream, FileEncoding.Default, leaveOpen: true))
            {
                await writer.WriteUInt32Async((uint)Id, cancellationToken).ConfigureAwait(false);
                await writer.WriteUInt32Async((uint)ParentId, cancellationToken).ConfigureAwait(false);
            }

            await base.SerializeAsync(stream, cancellationToken).ConfigureAwait(false);
        }
    }
}
#endif
