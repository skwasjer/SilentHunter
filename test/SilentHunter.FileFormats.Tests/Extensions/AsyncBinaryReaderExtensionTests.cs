using System.Diagnostics.CodeAnalysis;
using System.Runtime.InteropServices;
using System.Text;
using SilentHunter.FileFormats.IO;
using SilentHunter.Testing.FluentAssertions;

namespace SilentHunter.FileFormats.Extensions;

public class AsyncBinaryReaderExtensionTests
{
    private const string Utf8String = "Şớოε şặмрĺê ÄŚĈÍ|-ť℮χŧ";
    private static readonly char[] NullTerminator = ['\0'];
    private static readonly char[] CrLfTerminators = ['\r', '\n'];
    private static readonly string CrLfTerminator = "\r\n";

    [Fact]
    public async Task ReadStructAsync_should_read_color()
    {
        var expected = System.Drawing.Color.FromArgb(0x33, 0x66, 0x99, 0xcc);
        using var reader = new AsyncBinaryReader(new MemoryStream([expected.A, expected.R, expected.G, expected.B]));
        System.Drawing.Color color = await reader.ReadStructAsync<System.Drawing.Color>(TestContext.Current.CancellationToken);
        color.Should().BeOfType<System.Drawing.Color>().And.Be(expected);
        reader.BaseStream.Should().BeEof();
    }

    private enum IntEnum
    {
        A = 100,
        B
    }

    [Fact]
    public async Task ReadStructAsync_should_read_enum()
    {
        const IntEnum expected = IntEnum.B;
        using var reader = new AsyncBinaryReader(new MemoryStream(BitConverter.GetBytes((int)expected)));
        IntEnum value = await reader.ReadStructAsync<IntEnum>(TestContext.Current.CancellationToken);
        value.Should().Be(expected);
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    public async Task ReadStructAsync_should_read_nullable_enum()
    {
        const IntEnum expected = IntEnum.B;
        using var reader = new AsyncBinaryReader(new MemoryStream(BitConverter.GetBytes((int)expected)));
        IntEnum? value = await reader.ReadStructAsync<IntEnum?>(TestContext.Current.CancellationToken);
        value.Should().Be(expected);
        reader.BaseStream.Should().BeEof();
    }

    private enum LongEnum : ulong
    {
        A = 1234567890123456,
        B
    }

    [Fact]
    public async Task ReadStructAsync_should_read_enum_with_alternate_underlying_type()
    {
        const LongEnum expected = LongEnum.B;
        using var reader = new AsyncBinaryReader(new MemoryStream(BitConverter.GetBytes((long)expected)));
        LongEnum value = await reader.ReadStructAsync<LongEnum>(TestContext.Current.CancellationToken);
        value.Should().Be(expected);
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    public async Task ReadStructAsync_should_read_true_boolean()
    {
        using var reader = new AsyncBinaryReader(new MemoryStream([0xA0]));
        bool value = await reader.ReadStructAsync<bool>(TestContext.Current.CancellationToken);
        value.Should().BeTrue();
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    public async Task ReadStructAsync_should_read_false_boolean()
    {
        using var reader = new AsyncBinaryReader(new MemoryStream([0]));
        bool value = await reader.ReadStructAsync<bool>(TestContext.Current.CancellationToken);
        value.Should().BeFalse();
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    public async Task ReadStructAsync_should_read_nullable_true_boolean()
    {
        using var reader = new AsyncBinaryReader(new MemoryStream([0xA0]));
        bool? value = await reader.ReadStructAsync<bool?>(TestContext.Current.CancellationToken);
        value.Should().BeTrue();
        reader.BaseStream.Should().BeEof();
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    private struct CustomStruct
    {
        public byte Byte;
        public sbyte Sbyte;
        public short Short;
        public ushort UShort;
        public int Int32;
        public uint UInt32;
        public long Int64;
        public ulong UInt64;
        public bool Bool;
        public float Float;
        public double Double;
        public decimal Decimal;
    }

    [Fact]
    public async Task ReadStructAsync_should_read_struct()
    {
        var expected = new CustomStruct
        {
            Byte = 0x10,
            Sbyte = -0x10,
            UShort = 0x2ABC,
            Short = -0x2ABC,
            UInt32 = 0x400ABC00,
            Int32 = -0x400ABC00,
            UInt64 = 0x7000000ABC000000,
            Int64 = -0x7000000ABC000000,
            Bool = true,
            Float = 12345.678f,
            Double = 123456789.123456789d,
            Decimal = 123456789.123456789m
        };

        byte[] source = [0x10, 0xf0, 0x44, 0xd5, 0xbc, 0x2a, 0x00, 0x44, 0xf5, 0xbf, 0x00, 0xbc, 0x0a, 0x40, 0x00, 0x00, 0x00, 0x44, 0xf5, 0xff, 0xff, 0x8f, 0x00, 0x00, 0x00, 0xbc, 0x0a, 0x00, 0x00, 0x70, 0x01, 0x00, 0x00, 0x00, 0xb6, 0xe6, 0x40, 0x46, 0x75, 0x6b, 0x7e, 0x54, 0x34, 0x6f, 0x9d, 0x41, 0x00, 0x00, 0x09, 0x00, 0x00, 0x00, 0x00, 0x00, 0x15, 0x5f, 0xd0, 0xac, 0x4b, 0x9b, 0xb6, 0x01];

        using var reader = new AsyncBinaryReader(new MemoryStream(source));
        CustomStruct value = await reader.ReadStructAsync<CustomStruct>(TestContext.Current.CancellationToken);
        value.Should().Be(expected);
        reader.BaseStream.Should().BeEof();
    }

    [StructLayout(LayoutKind.Sequential, Pack = 1, CharSet = CharSet.Auto)]
    private struct StringStructByval
    {
        public int First;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 100)]
        public string Text;
        public int Last;
    }

    [Fact]
    public async Task ReadStructAsync_should_read_struct_with_string_byval()
    {
        var expected = new StringStructByval
        {
            First = 0x12345678,
            Text = Utf8String,
            Last = 0x76543210
        };

        byte[] source = [0x78, 0x56, 0x34, 0x12, 0x5e, 0x01, 0xdb, 0x1e, 0xdd, 0x10, 0xb5, 0x03, 0x20, 0x00, 0x5f, 0x01, 0xb7, 0x1e, 0x3c, 0x04, 0x40, 0x04, 0x3a, 0x01, 0xea, 0x00, 0x20, 0x00, 0xc4, 0x00, 0x5a, 0x01, 0x08, 0x01, 0xcd, 0x00, 0x7c, 0x00, 0x2d, 0x00, 0x65, 0x01, 0x2e, 0x21, 0xc7, 0x03, 0x67, 0x01, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x00, 0x10, 0x32, 0x54, 0x76];

        using var reader = new AsyncBinaryReader(new MemoryStream(source));
        StringStructByval value = await reader.ReadStructAsync<StringStructByval>(TestContext.Current.CancellationToken);
        value.Should().Be(expected);
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadStructAsync_should_throw_when_type_size_exceeds_available_data()
    {
        using var reader = new AsyncBinaryReader(new MemoryStream([0, 1, 2, 3]));
        Func<Task> action = async () => await reader.ReadStructAsync<CustomStruct>(TestContext.Current.CancellationToken);
        await action.Should().ThrowAsync<EndOfStreamException>();
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    public async Task ReadStringAsync_should_read_string_of_arbitrary_size()
    {
        int count = 8;
        int count2 = Utf8String.Length - count;
        using var reader = new AsyncBinaryReader(new MemoryStream(Encoding.UTF8.GetBytes(Utf8String)));
        (await reader.ReadStringAsync(count, TestContext.Current.CancellationToken)).Should().Be(Utf8String.Substring(0, count));
        (await reader.ReadStringAsync(count2, TestContext.Current.CancellationToken)).Should().Be(Utf8String.Substring(count));
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadStringAsync_should_throw_when_arbitrary_size_exceeds_available_data()
    {
        int count = 5000;
        using var reader = new AsyncBinaryReader(new MemoryStream(Encoding.UTF8.GetBytes("Small string")));
        Func<Task> action = async () => await reader.ReadStringAsync(count, TestContext.Current.CancellationToken);
        await action.Should().ThrowAsync<EndOfStreamException>();
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    public async Task ReadNullTerminatedStringAsync_should_read_strings_terminated_by_null()
    {
        using var reader = new AsyncBinaryReader(new MemoryStream(Encoding.UTF8.GetBytes(string.Format("First\0\0{0}\0Last\0", Utf8String))));
        (await reader.ReadNullTerminatedStringAsync(TestContext.Current.CancellationToken)).Should().Be("First");
        (await reader.ReadNullTerminatedStringAsync(TestContext.Current.CancellationToken)).Should().BeEmpty();
        (await reader.ReadNullTerminatedStringAsync(TestContext.Current.CancellationToken)).Should().Be(Utf8String);
        (await reader.ReadNullTerminatedStringAsync(TestContext.Current.CancellationToken)).Should().Be("Last");
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    public async Task ReadStringAsync_should_read_strings_terminated_by_any_character()
    {
        using var reader = new AsyncBinaryReader(new MemoryStream(Encoding.UTF8.GetBytes(string.Format("First\r\n\r\n{0}\r\nLast\r\n", Utf8String))));
        (await reader.ReadStringAsync(CrLfTerminators, TestContext.Current.CancellationToken)).Should().Be("First");
        (await reader.ReadStringAsync(CrLfTerminators, TestContext.Current.CancellationToken)).Should().BeEmpty();
        (await reader.ReadStringAsync(CrLfTerminators, TestContext.Current.CancellationToken)).Should().BeEmpty();
        (await reader.ReadStringAsync(CrLfTerminators, TestContext.Current.CancellationToken)).Should().BeEmpty();
        (await reader.ReadStringAsync(CrLfTerminators, TestContext.Current.CancellationToken)).Should().Be(Utf8String);
        (await reader.ReadStringAsync(CrLfTerminators, TestContext.Current.CancellationToken)).Should().BeEmpty();
        (await reader.ReadStringAsync(CrLfTerminators, TestContext.Current.CancellationToken)).Should().Be("Last");
        (await reader.ReadStringAsync(CrLfTerminators, TestContext.Current.CancellationToken)).Should().BeEmpty();
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    public async Task ReadStringAsync_should_read_strings_terminated_by_string()
    {
        using (var reader = new AsyncBinaryReader(new MemoryStream(Encoding.UTF8.GetBytes(string.Format("Fir\rst\r\n\r\n{0}\r\nL\rast\r\n", Utf8String)))))
        {
            (await reader.ReadStringAsync(CrLfTerminator, TestContext.Current.CancellationToken)).Should().Be("Fir\rst");
            (await reader.ReadStringAsync(CrLfTerminator, TestContext.Current.CancellationToken)).Should().BeEmpty();
            (await reader.ReadStringAsync(CrLfTerminator, TestContext.Current.CancellationToken)).Should().Be(Utf8String);
            (await reader.ReadStringAsync(CrLfTerminator, TestContext.Current.CancellationToken)).Should().Be("L\rast");
            reader.BaseStream.Should().BeEof();
        }

        const string terminator = "123456789";

        using (var reader = new AsyncBinaryReader(new MemoryStream(Encoding.UTF8.GetBytes(string.Format("abc1234def{0}ghi{0}{0}jklmno1234{0}123pqrs{0}", terminator)))))
        {
            (await reader.ReadStringAsync(terminator, TestContext.Current.CancellationToken)).Should().Be("abc1234def");
            (await reader.ReadStringAsync(terminator, TestContext.Current.CancellationToken)).Should().Be("ghi");
            (await reader.ReadStringAsync(terminator, TestContext.Current.CancellationToken)).Should().BeEmpty();
            (await reader.ReadStringAsync(terminator, TestContext.Current.CancellationToken)).Should().Be("jklmno1234");
            (await reader.ReadStringAsync(terminator, TestContext.Current.CancellationToken)).Should().Be("123pqrs");
            reader.BaseStream.Should().BeEof();
        }
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadStringAsync_should_throw_when_string_is_not_terminated()
    {
        using var reader = new AsyncBinaryReader(new MemoryStream(Encoding.UTF8.GetBytes("String")));
        Func<Task<string>> action = async () => await reader.ReadStringAsync(NullTerminator, TestContext.Current.CancellationToken);
        await action.Should().ThrowAsync<EndOfStreamException>();
        reader.BaseStream.Should().BeEof();
    }

    [Fact]
    [SuppressMessage("ReSharper", "AccessToDisposedClosure")]
    public async Task ReadStringAsync_should_throw_when_cancelled_before_reading()
    {
        using var cancellationTokenSource = new CancellationTokenSource();
        cancellationTokenSource.Cancel();
        using var reader = new AsyncBinaryReader(new MemoryStream(Encoding.UTF8.GetBytes("value")));

        Func<Task> action = async () => await reader.ReadStringAsync(1, cancellationTokenSource.Token);

        await action.Should().ThrowAsync<OperationCanceledException>();
    }
}
