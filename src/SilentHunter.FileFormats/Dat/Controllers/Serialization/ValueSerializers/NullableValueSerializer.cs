using SilentHunter.FileFormats.Extensions;

namespace SilentHunter.FileFormats.Dat.Controllers.Serialization;

/// <summary>
/// Serializes and deserializes nullable values.
/// </summary>
public class NullableValueSerializer : IControllerValueSerializer
{
    private readonly IList<IControllerValueSerializer> _serializers = new List<IControllerValueSerializer>
    {
        new BooleanValueSerializer(),
        new ColorValueSerializer(),
        new DateTimeValueSerializer()
    };

    /// <inheritdoc />
    public bool IsSupported(ControllerSerializationContext context)
    {
        return Nullable.GetUnderlyingType(context.Type) is not null;
    }

    /// <inheritdoc />
    public void Serialize(BinaryWriter writer, ControllerSerializationContext serializationContext, object? value)
    {
        if (value is null)
        {
            // TODO: check if null we can actually write...
            return;
        }

        writer.WriteStruct(value);
    }

    /// <inheritdoc />
    public object? Deserialize(BinaryReader reader, ControllerSerializationContext serializationContext)
    {
        Type underlyingType = Nullable.GetUnderlyingType(serializationContext.Type)
            ?? throw new InvalidOperationException($"Type {serializationContext.Type.FullName} is not a nullable type.");

        var innerContext = new ControllerSerializationContext(underlyingType, serializationContext.Controller);
        IControllerValueSerializer? serializer = _serializers.FirstOrDefault(s => s.IsSupported(innerContext));

        return serializer is not null
            ? serializer.Deserialize(reader, serializationContext)
            : reader.ReadStruct(underlyingType);
    }
}
