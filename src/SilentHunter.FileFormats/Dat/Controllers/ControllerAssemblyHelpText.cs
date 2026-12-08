#nullable enable
using System.Collections;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using System.Xml;

namespace SilentHunter.FileFormats.Dat.Controllers;

/// <summary>
/// Encapsulates XML documentation file that is generated for a <see cref="IControllerAssembly" />, and allows querying for this documentation by key, type or member (field).
/// </summary>
/// <remarks>
/// Uses lazy loading, so file will only be read when key is requested. Dispose this instance to release any owned stream or reader.
/// </remarks>
public sealed class ControllerAssemblyHelpText : IControllerAssemblyHelpText, IDisposable
{
    [DebuggerBrowsable(DebuggerBrowsableState.Never)]
    [EditorBrowsable(EditorBrowsableState.Never)]
    private readonly Lazy<ReadOnlyDictionary<string, string>> _loadHelpText;
    private Action? _disposeOwnedResources;

    /// <summary>
    /// Initializes a new instance of the <see cref="ControllerAssemblyHelpText" /> using specified <paramref name="documentationFilePath" />.
    /// </summary>
    /// <param name="documentationFilePath">The path of the XML document file.</param>
    public ControllerAssemblyHelpText(string documentationFilePath)
        : this(XmlReader.Create(documentationFilePath))
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ControllerAssemblyHelpText" /> using specified <paramref name="stream" />.
    /// </summary>
    /// <param name="stream">The stream to read the XML documentation from.</param>
    /// <param name="disposeStream">true to dispose the stream when loading completes or this instance is disposed</param>
    public ControllerAssemblyHelpText(Stream stream, bool disposeStream = true)
        : this(XmlReader.Create(stream), true, disposeStream ? stream : null)
    {
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ControllerAssemblyHelpText" /> using specified <paramref name="xmlReader" />.
    /// </summary>
    /// <param name="xmlReader">The XML reader to read the XML documentation from.</param>
    /// <param name="disposeReader">true to dispose the reader when loading completes or this instance is disposed</param>
    public ControllerAssemblyHelpText(XmlReader xmlReader, bool disposeReader = true)
        : this(xmlReader, disposeReader, null)
    {
    }

    private ControllerAssemblyHelpText(XmlReader xmlReader, bool disposeReader, Stream? stream)
    {
        if (xmlReader is null)
        {
            throw new ArgumentNullException(nameof(xmlReader));
        }

        if (disposeReader)
        {
            _disposeOwnedResources = stream is null
                ? xmlReader.Dispose
                : () => DisposeReaderAndStream(xmlReader, stream);
        }

        _loadHelpText = new Lazy<ReadOnlyDictionary<string, string>>(
            () =>
            {
                try
                {
                    return LoadHelpText(xmlReader);
                }
                finally
                {
                    DisposeOwnedResources();
                }
            },
            LazyThreadSafetyMode.ExecutionAndPublication
        );
    }

    /// <summary>
    /// Disposes the owned stream or reader.
    /// </summary>
    public void Dispose()
    {
        DisposeOwnedResources();
    }

    /// <inheritdoc />
    public string this[string key]
    {
        get
        {
            if (key is null)
            {
                throw new ArgumentNullException(nameof(key));
            }

            if (TryGetValue(key, out string? value))
            {
                return value;
            }

            throw new KeyNotFoundException($"Key '{key}' not found.");
        }
    }

    /// <inheritdoc />
    public string this[Type type]
    {
        get
        {
            if (type is null)
            {
                throw new ArgumentNullException(nameof(type));
            }

            if (TryGetValue(type, out string? value))
            {
                return value;
            }

            throw new KeyNotFoundException($"Key '{type.FullName}' not found.");
        }
    }

    /// <inheritdoc />
    public string this[MemberInfo member]
    {
        get
        {
            if (member is null)
            {
                throw new ArgumentNullException(nameof(member));
            }

            if (member.DeclaringType is null)
            {
                throw new InvalidOperationException("Member must be declared by a type.");
            }

            if (TryGetValue(member, out string? value))
            {
                return value;
            }

            throw new KeyNotFoundException($"Key '{member.Name}' not found.");
        }
    }

    /// <inheritdoc />
    public bool ContainsKey(string key)
    {
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
        return key is not null && _loadHelpText.Value.ContainsKey(key);
    }

    /// <inheritdoc />
    public bool ContainsKey(Type key)
    {
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
        return key is not null && ContainsKey(GetKey(key));
    }

    /// <inheritdoc />
    public bool ContainsKey(MemberInfo key)
    {
        // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
        return key?.DeclaringType is not null && ContainsKey(GetKey(key));
    }

    /// <inheritdoc />
    public bool TryGetValue(string key, [NotNullWhen(true)] out string? value)
    {
        return _loadHelpText.Value.TryGetValue(key, out value);
    }

    /// <inheritdoc />
    public bool TryGetValue(Type key, [NotNullWhen(true)] out string? value)
    {
        value = null;
        // ReSharper disable once ConditionIsAlwaysTrueOrFalseAccordingToNullableAPIContract
        return key is not null && TryGetValue(GetKey(key), out value);
    }

    /// <inheritdoc />
    public bool TryGetValue(MemberInfo key, [NotNullWhen(true)] out string? value)
    {
        value = null;
        // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
        return key?.DeclaringType is not null && TryGetValue(GetKey(key), out value);
    }

    /// <summary>
    /// Gets all help text keys.
    /// </summary>
    public IEnumerable<string> Keys { get => _loadHelpText.Value.Keys; }

    /// <summary>
    /// Gets all help text values.
    /// </summary>
    public IEnumerable<string> Values { get => _loadHelpText.Value.Values; }

    /// <inheritdoc />
    public IEnumerator<KeyValuePair<string, string>> GetEnumerator()
    {
        return _loadHelpText.Value.GetEnumerator();
    }

    /// <inheritdoc />
    IEnumerator IEnumerable.GetEnumerator()
    {
        return GetEnumerator();
    }

    /// <inheritdoc />
    public int Count { get => _loadHelpText.Value.Count; }

    private void DisposeOwnedResources()
    {
        Interlocked.Exchange(ref _disposeOwnedResources, null)?.Invoke();
    }

    private static void DisposeReaderAndStream(XmlReader xmlReader, Stream stream)
    {
        try
        {
            xmlReader.Dispose();
        }
        finally
        {
            stream.Dispose();
        }
    }

    private static ReadOnlyDictionary<string, string> LoadHelpText(XmlReader xmlReader)
    {
        var dict = new Dictionary<string, string>();
        do
        {
            if (!xmlReader.ReadToFollowing("member"))
            {
                break;
            }

            string? name = xmlReader.GetAttribute("name");
            if (string.IsNullOrEmpty(name) || name.StartsWith("M:"))
            {
                continue;
            }

            if (!xmlReader.ReadToDescendant("summary"))
            {
                break;
            }

            dict.Add(name, xmlReader.ReadInnerXml().Trim());
        } while (!xmlReader.EOF);

        return new ReadOnlyDictionary<string,string>(dict);
    }

    private static string GetKey(MemberInfo key)
    {
        return $"{key.MemberType.ToString()[0]}:{key.DeclaringType?.FullName}.{key.Name}";
    }

    private static string GetKey(Type key)
    {
        return "T:" + key.FullName;
    }
}
