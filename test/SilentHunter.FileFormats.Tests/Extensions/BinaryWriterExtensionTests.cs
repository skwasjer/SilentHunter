using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using SilentHunter.Testing.FluentAssertions;

namespace SilentHunter.FileFormats.Extensions;

public class BinaryWriterExtensionTests
{
    private enum SampleEnum
    {
        First = 100,
        Second
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct SampleStruct
    {
        public int First;
        public short Second;
    }

    [Fact]
    public void WriteNullTerminatedString_should_append_null_terminator()
    {
        using var stream = new MemoryStream();

        // Act
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.WriteNullTerminatedString("value");
        }

        // Assert
        stream.ToArray().Should().Equal(Encoding.UTF8.GetBytes("value\0"));
    }

    [Fact]
    public void Write_should_write_fixed_length_string_with_padding()
    {
        using var stream = new MemoryStream();

        // Act
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write("Hi", 4, '.');
        }

        // Assert
        stream.ToArray().Should().Equal(Encoding.UTF8.GetBytes("Hi.."));
    }

    [Fact]
    public void Write_should_write_string_without_length_prefix()
    {
        const string value = "value";
        using var stream = new MemoryStream();

        // Act
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(value, lengthPrefixed: false);
        }

        // Assert
        stream.ToArray().Should().Equal(Encoding.UTF8.GetBytes(value));
    }

    [Fact]
    public void Write_should_write_string_with_length_prefix()
    {
        const string value = "value";
        using var stream = new MemoryStream();

        // Act
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write(value, lengthPrefixed: true);
        }

        // Assert
        using var expectedStream = new MemoryStream();
        using (var expectedWriter = new BinaryWriter(expectedStream, Encoding.UTF8, leaveOpen: true))
        {
            expectedWriter.Write(value);
        }

        stream.ToArray().Should().Equal(expectedStream.ToArray());
    }

    [Fact]
    public void Write_should_append_terminating_character()
    {
        using var stream = new MemoryStream();

        // Act
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.Write("value", '|');
        }

        // Assert
        stream.ToArray().Should().Equal(Encoding.UTF8.GetBytes("value|"));
    }

    [Fact]
    public void WriteStruct_should_write_boolean_and_arrays()
    {
        using var stream = new MemoryStream();

        // Act
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.WriteStruct(true);
            writer.WriteStruct(new byte[] { 0x10, 0x20 });
            writer.WriteStruct(new short[] { 0x1234, 0x5678 });
        }

        // Assert
        stream.ToArray().Should().Equal(1, 0x10, 0x20, 0x34, 0x12, 0x78, 0x56);
    }

    [Fact]
    public void WriteStruct_should_write_color_and_enum()
    {
        using var stream = new MemoryStream();

        // Act
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.WriteStruct(System.Drawing.Color.FromArgb(0x33, 0x66, 0x99, 0xcc));
            writer.WriteStruct(SampleEnum.Second);
        }

        // Assert
        stream.ToArray().Should().Equal(0x33, 0x66, 0x99, 0xcc, 0x65, 0x00, 0x00, 0x00);
    }

    [Fact]
    public void WriteStruct_should_write_marshaled_struct()
    {
        using var stream = new MemoryStream();

        // Act
        using (var writer = new BinaryWriter(stream, Encoding.UTF8, leaveOpen: true))
        {
            writer.WriteStruct(new SampleStruct { First = 0x12345678, Second = -0x1234 });
        }

        // Assert
        stream.ToArray().Should().Equal(0x78, 0x56, 0x34, 0x12, 0xcc, 0xed);
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public void Write_should_throw_when_fixed_length_is_shorter_than_string()
    {
        using var writer = new BinaryWriter(new MemoryStream(), Encoding.UTF8);

        // Act
        Action action = () => writer.Write("value", 4);

        // Assert
        action.Should().Throw<ArgumentOutOfRangeException>();
    }
}
