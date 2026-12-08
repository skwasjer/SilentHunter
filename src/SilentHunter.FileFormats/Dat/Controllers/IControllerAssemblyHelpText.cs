#nullable enable
using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace SilentHunter.FileFormats.Dat.Controllers;

/// <summary>
/// Represents help text for a controller assembly, accessible by key, type, or member.
/// </summary>
public interface IControllerAssemblyHelpText : IEnumerable<KeyValuePair<string, string>>
{
    /// <summary>
    /// Gets help text by type name.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns>The help text.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="key" /> is <see langword="null" />.</exception>
    /// <exception cref="KeyNotFoundException">Thrown if <paramref name="key" /> does not exist.</exception>
    string this[string key] { get; }

    /// <summary>
    /// Gets help text by type name.
    /// </summary>
    /// <param name="type">The type name.</param>
    /// <returns>The help text.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="type" /> is <see langword="null" />.</exception>
    /// <exception cref="KeyNotFoundException">Thrown if <paramref name="type" /> does not exist.</exception>
    string this[Type type] { get; }

    /// <summary>
    /// Gets help text by member.
    /// </summary>
    /// <param name="member">The member.</param>
    /// <returns>The help text.</returns>
    /// <exception cref="ArgumentNullException">Thrown if <paramref name="member" /> is <see langword="null" />.</exception>
    /// <exception cref="KeyNotFoundException">Thrown if <paramref name="member" /> does not exist.</exception>
    string this[MemberInfo member] { get; }

    /// <summary>
    /// Gets if the help text exists for the specified key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true" /> if the help text is available; <see langword="false" /> otherwise.</returns>
    bool ContainsKey(string key);

    /// <summary>
    /// Gets if the help text exists for the specified key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true" /> if the help text is available; <see langword="false" /> otherwise.</returns>
    bool ContainsKey(Type key);

    /// <summary>
    /// Gets if the help text exists for the specified key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <returns><see langword="true" /> if the help text is available; <see langword="false" /> otherwise.</returns>
    bool ContainsKey(MemberInfo key);

    /// <summary>
    /// Gets the help text if it exists for the specified key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The help text.</param>
    /// <returns><see langword="true" /> if the help text is available; <see langword="false" /> otherwise.</returns>
    bool TryGetValue(string key, [NotNullWhen(true)] out string? value);

    /// <summary>
    /// Gets the help text if it exists for the specified key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The help text.</param>
    /// <returns><see langword="true" /> if the help text is available; <see langword="false" /> otherwise.</returns>
    bool TryGetValue(Type key, [NotNullWhen(true)] out string? value);

    /// <summary>
    /// Gets the help text if it exists for the specified key.
    /// </summary>
    /// <param name="key">The key.</param>
    /// <param name="value">The help text.</param>
    /// <returns><see langword="true" /> if the help text is available; <see langword="false" /> otherwise.</returns>
    bool TryGetValue(MemberInfo key, [NotNullWhen(true)] out string? value);

    /// <summary>
    /// Gets the number of help entries.
    /// </summary>
    public int Count { get; }
}
