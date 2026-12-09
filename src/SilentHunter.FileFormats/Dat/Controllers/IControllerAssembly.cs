using System.Diagnostics.CodeAnalysis;
using System.Reflection;

namespace SilentHunter.FileFormats.Dat.Controllers;

/// <summary>
/// Encapsulates an assembly with controller types/definitions.
/// </summary>
public interface IControllerAssembly
{
    /// <summary>
    /// Gets the assembly.
    /// </summary>
    Assembly Assembly { get; }

    /// <summary>
    /// Gets the controller types per SH-profile.
    /// </summary>
    IReadOnlyDictionary<ControllerProfile, Dictionary<string, Type>> Controllers { get; }

    /// <summary>
    /// Gets the help text (documentation) helper.
    /// </summary>
    IControllerAssemblyHelpText HelpText { get; }

    /// <summary>
    /// Gets a controller type by <paramref name="controllerName" /> and <paramref name="profile" />.
    /// </summary>
    /// <param name="controllerName">The controller name.</param>
    /// <param name="profile">The SH-profile.</param>
    /// <param name="controllerType">Returns the controller type.</param>
    bool TryGetControllerType(string controllerName, ControllerProfile profile, [NotNullWhen(true)] out Type? controllerType);

    /// <summary>
    /// Get the controller type for each profile that matches the <paramref name="controllerName" />.
    /// </summary>
    /// <param name="controllerName">The controller name.</param>
    /// <returns>All controller types that contain the controller by name.</returns>
    IEnumerable<Type> GetControllerTypesByName(string controllerName);

    /// <summary>
    /// Get each controller profile that contains the <paramref name="controllerName" />.
    /// </summary>
    /// <param name="controllerName">The controller name.</param>
    /// <returns>All profiles that contain the controller by name.</returns>
    IEnumerable<ControllerProfile> GetControllerProfilesByName(string controllerName);
}
