using SilentHunter.Controllers.Decoration;
using SilentHunter.FileFormats.Extensions;

namespace SilentHunter.FileFormats.Dat.Controllers.Serialization;

/// <summary>
/// Serializes and deserializes null terminated strings.
/// </summary>
public class StringValueSerializer : ControllerValueSerializer<string?>
{
    /// <inheritdoc />
    public override bool IsSupported(ControllerSerializationContext context)
    {
        return base.IsSupported(context) && !context.Member.HasAttribute<FixedStringAttribute>();
    }

    /// <inheritdoc />
    public override void Serialize(BinaryWriter writer, ControllerSerializationContext serializationContext, string? value)
    {
        if (value is not null)
        {
            // Write the variable string with one zero.
            writer.Write(value, '\0');
        }
    }

    /// <inheritdoc />
    public override string? Deserialize(BinaryReader reader, ControllerSerializationContext serializationContext)
    {
        if (reader.BaseStream.Position == reader.BaseStream.Length)
        {
            return null;
        }

        return reader.ReadNullTerminatedString();
    }
}
