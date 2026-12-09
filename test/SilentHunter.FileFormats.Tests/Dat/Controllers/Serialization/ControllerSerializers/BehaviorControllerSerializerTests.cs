using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using SilentHunter.Controllers;
using SilentHunter.Controllers.Decoration;

namespace SilentHunter.FileFormats.Dat.Controllers.Serialization;

public sealed class BehaviorControllerSerializerTests
{
    private sealed class TestBehaviorController : BehaviorController
    {
#pragma warning disable 649
        public string? StringValue;

        [Optional]
        public int? OptionalNullableValue;

        public int RequiredValue;
#pragma warning restore 649
    }

    private sealed class TestBehaviorControllerSerializer : BehaviorControllerSerializer
    {
        public bool ReturnNullFromRead { get; set; }

        public object? DeserializeFieldForTest(BinaryReader reader, ControllerSerializationContext serializationContext)
        {
            return DeserializeField(reader, serializationContext);
        }

        public void SerializeFieldForTest(BinaryWriter writer, ControllerSerializationContext serializationContext, object? value)
        {
            SerializeField(writer, serializationContext, value);
        }

        protected override object? ReadField(BinaryReader reader, ControllerSerializationContext serializationContext)
        {
            return ReturnNullFromRead ? null : base.ReadField(reader, serializationContext);
        }
    }

    [Fact]
    public void DeserializeField_should_return_null_for_null_string_value()
    {
        using BinaryReader reader = CreateFieldReader(nameof(TestBehaviorController.StringValue));
        var sut = new TestBehaviorControllerSerializer();

        // Act
        object? value = sut.DeserializeFieldForTest(reader, CreateContext(nameof(TestBehaviorController.StringValue)));

        // Assert
        value.Should().BeNull();
    }

    [Fact]
    public void DeserializeField_should_return_null_for_missing_optional_nullable_field()
    {
        using var reader = new BinaryReader(new MemoryStream(), FileEncoding.Default);
        var sut = new TestBehaviorControllerSerializer();

        // Act
        object? value = sut.DeserializeFieldForTest(reader, CreateContext(nameof(TestBehaviorController.OptionalNullableValue)));

        // Assert
        value.Should().BeNull();
    }

    [Fact]
    public void DeserializeField_should_return_null_and_rewind_for_skipped_optional_field()
    {
        using BinaryReader reader = CreateFieldReader("DifferentField");
        var sut = new TestBehaviorControllerSerializer();

        // Act
        object? value = sut.DeserializeFieldForTest(reader, CreateContext(nameof(TestBehaviorController.OptionalNullableValue)));

        // Assert
        value.Should().BeNull();
        reader.BaseStream.Position.Should().Be(0);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public void DeserializeField_should_throw_when_required_non_nullable_value_is_null()
    {
        using var reader = new BinaryReader(new MemoryStream(), FileEncoding.Default);
        var sut = new TestBehaviorControllerSerializer { ReturnNullFromRead = true };

        // Act
        Action act = () => sut.DeserializeFieldForTest(reader, CreateContext(nameof(TestBehaviorController.RequiredValue)));

        // Assert
        act.Should().Throw<SilentHunterParserException>();
    }

    [Fact]
    public void SerializeField_should_allow_null_string_value()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, FileEncoding.Default);
        var sut = new TestBehaviorControllerSerializer();

        // Act
        sut.SerializeFieldForTest(writer, CreateContext(nameof(TestBehaviorController.StringValue)), null);

        // Assert
        stream.Length.Should().BeGreaterThan(0);
    }

    [Fact]
    public void SerializeField_should_omit_null_optional_non_string_value()
    {
        using var stream = new MemoryStream();
        using var writer = new BinaryWriter(stream, FileEncoding.Default);
        var sut = new TestBehaviorControllerSerializer();

        // Act
        sut.SerializeFieldForTest(writer, CreateContext(nameof(TestBehaviorController.OptionalNullableValue)), null);

        // Assert
        stream.ToArray().Should().BeEmpty();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public void SerializeField_should_throw_for_null_required_non_string_value()
    {
        using var writer = new BinaryWriter(new MemoryStream(), FileEncoding.Default);
        var sut = new TestBehaviorControllerSerializer();

        // Act
        Action act = () => sut.SerializeFieldForTest(writer, CreateContext(nameof(TestBehaviorController.RequiredValue)), null);

        // Assert
        act.Should().Throw<SilentHunterParserException>();
    }

    private static ControllerSerializationContext CreateContext(string fieldName)
    {
        FieldInfo field = typeof(TestBehaviorController).GetField(fieldName)!;
        return new ControllerSerializationContext(field, new TestBehaviorController());
    }

    private static BinaryReader CreateFieldReader(string fieldName)
    {
        byte[] name = FileEncoding.Default.GetBytes(fieldName + '\0');
        var stream = new MemoryStream();
        using (var writer = new BinaryWriter(stream, FileEncoding.Default, true))
        {
            writer.Write(name.Length);
            writer.Write(name);
        }

        stream.Position = 0;
        return new BinaryReader(stream, FileEncoding.Default);
    }
}
