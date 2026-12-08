using System.Reflection;
using System.Reflection.Emit;
using System.Text;
using System.Xml;
using SilentHunter.Testing.IO;

namespace SilentHunter.FileFormats.Dat.Controllers;

public sealed class ControllerAssemblyHelpTextTests
{
    private static readonly Type DocumentedType = typeof(ControllerAssemblyHelpTextDocumentedType);
    private static readonly FieldInfo DocumentedField = DocumentedType.GetField(nameof(ControllerAssemblyHelpTextDocumentedType.DocumentedField))!;

    [Fact]
    public void Should_lookup_help_text_by_string_type_and_member()
    {
        ControllerAssemblyHelpText sut = CreateHelpText();
        string typeKey = GetTypeKey();
        string fieldKey = GetFieldKey();
        MethodInfo documentedMethod = DocumentedType.GetMethod(nameof(ControllerAssemblyHelpTextDocumentedType.DocumentedMethod))!;

        sut[typeKey].Should().Be("Type summary.");
        sut[DocumentedType].Should().Be("Type summary.");
        sut[DocumentedField].Should().Be("Field summary.");
        sut[fieldKey].Should().Be("Field summary.");
        sut.ContainsKey(DocumentedType).Should().BeTrue();
        sut.ContainsKey(DocumentedField).Should().BeTrue();
        sut.ContainsKey(documentedMethod).Should().BeFalse();
    }

    [Fact]
    public void Should_enumerate_loaded_entries_and_expose_count_keys_and_values()
    {
        ControllerAssemblyHelpText sut = CreateHelpText();

        sut.Count.Should().Be(2);
        sut.Keys.Should().BeEquivalentTo(GetTypeKey(), GetFieldKey());
        sut.Values.Should().BeEquivalentTo("Type summary.", "Field summary.");
        sut.ToArray()
            .Should()
            .BeEquivalentTo(
            [
                new KeyValuePair<string, string>(GetTypeKey(), "Type summary."),
                new KeyValuePair<string, string>(GetFieldKey(), "Field summary.")
            ]);
    }

    [Fact]
    public void Should_return_false_for_missing_keys_and_throw_from_indexers()
    {
        ControllerAssemblyHelpText sut = CreateHelpText();
        string missingKey = "T:Missing.Type";
        FieldInfo missingField = DocumentedType.GetField(nameof(ControllerAssemblyHelpTextDocumentedType.UndocumentedField))!;
        Type missingType = typeof(object);

        sut.ContainsKey(missingKey).Should().BeFalse();
        sut.ContainsKey(missingType).Should().BeFalse();
        sut.ContainsKey(missingField).Should().BeFalse();
        sut.TryGetValue(missingKey, out _).Should().BeFalse();
        sut.TryGetValue(missingType, out _).Should().BeFalse();
        sut.TryGetValue(missingField, out _).Should().BeFalse();

        Action getByKey = () => _ = sut[missingKey];
        Action getByType = () => _ = sut[missingType];
        Action getByMember = () => _ = sut[missingField];

        getByKey.Should().Throw<KeyNotFoundException>();
        getByType.Should().Throw<KeyNotFoundException>();
        getByMember.Should().Throw<KeyNotFoundException>();
    }

    [Fact]
    public void Should_ignore_members_without_a_summary()
    {
        ControllerAssemblyHelpText sut = CreateHelpText();

        sut.ContainsKey(GetMissingSummaryFieldKey()).Should().BeFalse();
        sut.Count.Should().Be(2);
    }

    [Fact]
    public void Should_handle_members_without_a_declaring_type()
    {
        ControllerAssemblyHelpText sut = CreateHelpText();
        MethodInfo globalMethod = CreateGlobalMethod();

        globalMethod.DeclaringType.Should().BeNull();
        sut.ContainsKey(globalMethod).Should().BeFalse();
        sut.TryGetValue(globalMethod, out _).Should().BeFalse();

        Action getByMember = () => _ = sut[globalMethod];

        getByMember.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Should_dispose_owned_stream_even_when_help_text_is_not_loaded()
    {
        var stream = new DisposalTrackingStream(Encoding.UTF8.GetBytes("<doc />"));
        var sut = new ControllerAssemblyHelpText(stream);

        sut.Dispose();

        stream.IsDisposed.Should().BeTrue();
    }

    [Fact]
    public void Should_not_dispose_caller_owned_stream()
    {
        var stream = new DisposalTrackingStream(Encoding.UTF8.GetBytes("<doc />"));
        var sut = new ControllerAssemblyHelpText(stream, disposeStream: false);

        sut.Dispose();

        stream.IsDisposed.Should().BeFalse();
        stream.Dispose();
    }

    [Fact]
    public void Should_dispose_owned_reader_even_when_help_text_is_not_loaded()
    {
        var stream = new DisposalTrackingStream(Encoding.UTF8.GetBytes("<doc />"));
        XmlReader reader = XmlReader.Create(stream, new XmlReaderSettings { CloseInput = true });
        var sut = new ControllerAssemblyHelpText(reader);

        sut.Dispose();

        stream.IsDisposed.Should().BeTrue();
    }

    [Fact]
    public void Should_not_dispose_caller_owned_reader()
    {
        var stream = new DisposalTrackingStream(Encoding.UTF8.GetBytes("<doc />"));
        using XmlReader reader = XmlReader.Create(stream, new XmlReaderSettings { CloseInput = true });
        var sut = new ControllerAssemblyHelpText(reader, disposeReader: false);

        sut.Dispose();

        stream.IsDisposed.Should().BeFalse();
    }

    private static ControllerAssemblyHelpText CreateHelpText()
    {
        string xml = $"""
                      <doc>
                        <members>
                          <member name="{GetTypeKey()}"><summary>Type summary.</summary></member>
                          <member name="{GetFieldKey()}"><summary>Field summary.</summary></member>
                          <member name="M:{DocumentedType.FullName}.{nameof(ControllerAssemblyHelpTextDocumentedType.DocumentedMethod)}"><summary>Method summary.</summary></member>
                          <member name="{GetMissingSummaryFieldKey()}"></member>
                        </members>
                      </doc>
                      """;

        return new ControllerAssemblyHelpText(new MemoryStream(Encoding.UTF8.GetBytes(xml)));
    }

    private static string GetTypeKey() => $"T:{DocumentedType.FullName}";

    private static string GetFieldKey() => $"F:{DocumentedType.FullName}.{nameof(ControllerAssemblyHelpTextDocumentedType.DocumentedField)}";

    private static string GetMissingSummaryFieldKey() => $"F:{DocumentedType.FullName}.{nameof(ControllerAssemblyHelpTextDocumentedType.MissingSummaryField)}";

    private static MethodInfo CreateGlobalMethod()
    {
        var assembly = AssemblyBuilder.DefineDynamicAssembly(
            new AssemblyName($"{nameof(ControllerAssemblyHelpTextTests)}_{Guid.NewGuid():N}"),
            AssemblyBuilderAccess.Run
        );
        ModuleBuilder module = assembly.DefineDynamicModule("GlobalMethods");
        module.DefineGlobalMethod("GlobalMethod", MethodAttributes.Public | MethodAttributes.Static, typeof(void), Type.EmptyTypes)
            .GetILGenerator()
            .Emit(OpCodes.Ret);
        module.CreateGlobalFunctions();

        return module.GetMethod("GlobalMethod")!;
    }

}

internal sealed class ControllerAssemblyHelpTextDocumentedType
{
    public string DocumentedField = string.Empty;
    public string MissingSummaryField = string.Empty;
    public string UndocumentedField = string.Empty;

    public void DocumentedMethod()
    {
    }
}
