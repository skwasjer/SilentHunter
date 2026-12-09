using System.Collections.ObjectModel;
using System.Diagnostics.CodeAnalysis;
using System.IO.Abstractions;
using System.Reflection;
using SilentHunter.Controllers;
using SilentHunter.FileFormats.Extensions;
using Testably.Abstractions;

namespace SilentHunter.FileFormats.Dat.Controllers;

/// <summary>
/// Represents a wrapper for <see cref="Assembly" /> that gets all types that inherit from <see cref="Controller" />. Provides methods to get a specific controller type for a specific Silent Hunter game version.
/// </summary>
public sealed class ControllerAssembly : IControllerAssembly, IDisposable
{
    private readonly IFileSystem _fileSystem;
    private const BindingFlags ResolveBindingFlags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly | BindingFlags.Static;

    /// <summary>
    /// Initializes a new instance of the <see cref="ControllerAssembly" /> using specified <paramref name="assembly" />.
    /// </summary>
    /// <param name="assembly">The assembly containing types that inherit from <see cref="Controller" />.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="assembly" /> is null.</exception>
    public ControllerAssembly(Assembly assembly)
        : this(
            () => assembly.DefinedTypes,
            // ReSharper disable once ConditionalAccessQualifierIsNonNullableAccordingToAPIContract
            assembly?.Location ?? throw new ArgumentNullException(nameof(assembly)),
            new RealFileSystem()
        )
    {
        Assembly = assembly;
    }

    internal ControllerAssembly
    (
        Func<IEnumerable<TypeInfo>> definedTypesResolver,
        string assemblyLocation,
        IFileSystem fileSystem
    )
    {
        if (definedTypesResolver is null)
        {
            throw new ArgumentNullException(nameof(definedTypesResolver));
        }

        _fileSystem = fileSystem ?? throw new ArgumentNullException(nameof(fileSystem));

        Controllers = new ReadOnlyDictionary<ControllerProfile, Dictionary<string, Type>>(
            EnumControllers(definedTypesResolver)
        );

        LoadHelpText(assemblyLocation);
    }

    /// <summary>
    /// Disposes the help text instance owned by this controller assembly.
    /// </summary>
    public void Dispose()
    {
        (HelpText as IDisposable)?.Dispose();
    }

    /// <summary>
    /// Gets the assembly.
    /// </summary>
    public Assembly Assembly { get; } = null!;

    /// <summary>
    /// Gets the controller types per SH-profile.
    /// </summary>
    public IReadOnlyDictionary<ControllerProfile, Dictionary<string, Type>> Controllers { get; }

    /// <summary>
    /// Gets the help text (documentation) helper.
    /// </summary>
    public IControllerAssemblyHelpText HelpText { get; private set; } = null!;

    /// <summary>
    /// Gets a controller type by <paramref name="controllerName" /> and <paramref name="profile" />.
    /// </summary>
    /// <param name="controllerName">The controller name.</param>
    /// <param name="profile">The SH-profile.</param>
    /// <param name="controllerType">Returns the controller type.</param>
    public bool TryGetControllerType(string controllerName, ControllerProfile profile, [NotNullWhen(true)] out Type? controllerType)
    {
        if (Controllers.TryGetValue(profile, out Dictionary<string, Type> ctrls) && ctrls.TryGetValue(controllerName, out controllerType))
        {
            return true;
        }

        controllerType = null;
        return false;
    }

    /// <summary>
    /// Get the controller type for each profile that matches the <paramref name="controllerName" />.
    /// </summary>
    /// <param name="controllerName">The controller name.</param>
    /// <returns>All controller types that contain the controller by name.</returns>
    public IEnumerable<Type> GetControllerTypesByName(string controllerName)
    {
        IEnumerable<ControllerProfile> profiles = GetControllerProfilesByName(controllerName);
        return profiles
            .SelectMany(p => Controllers[p]
                .Where(c => c.Key == controllerName))
            .Select(c => c.Value);
    }

    /// <summary>
    /// Get each controller profile that contains the <paramref name="controllerName" />.
    /// </summary>
    /// <param name="controllerName">The controller name.</param>
    /// <returns>All profiles that contain the controller by name.</returns>
    public IEnumerable<ControllerProfile> GetControllerProfilesByName(string controllerName)
    {
        return Enum
            .GetValues(typeof(ControllerProfile))
            .Cast<ControllerProfile>()
            .Where(cp => cp != ControllerProfile.Unknown && TryGetControllerType(controllerName, cp, out _));
    }

    /// <summary>
    /// Loads controllers from the remote assembly. On order to qualify, the type must have ControllerAttribute applied.
    /// </summary>
    /// <param name="definedTypesResolver"></param>
    private static Dictionary<ControllerProfile, Dictionary<string, Type>> EnumControllers(Func<IEnumerable<TypeInfo>> definedTypesResolver)
    {
        IEnumerable<ControllerProfile> profilesWithoutUnknown = Enum.GetValues(typeof(ControllerProfile))
            .Cast<ControllerProfile>()
            .Where(p => p != ControllerProfile.Unknown);

        var controllerTypes = profilesWithoutUnknown.ToDictionary(cp => cp, _ => new Dictionary<string, Type>());

        IEnumerable<TypeInfo> definedTypes = definedTypesResolver();
        foreach (TypeInfo typeInfo in definedTypes.Where(t
                     => !IsFrameworkType(t) && t is { IsEnum: false, IsAbstract: false, IsInterface: false }))
        {
            ValidateNoProperties(typeInfo);

            if (typeInfo.IsController())
            {
                AddOrUpdateController(controllerTypes, typeInfo);
            }
        }

        return controllerTypes;
    }

    private static void AddOrUpdateController
    (
        Dictionary<ControllerProfile, Dictionary<string, Type>> controllerTypes,
        TypeInfo remoteType
    )
    {
        string controllerProfileStr = remoteType.FullName?.Substring(0, 3) ?? string.Empty;
        if (Enum.TryParse(controllerProfileStr, out ControllerProfile profile))
        {
            // Last wins.
            AddOrUpdateController(controllerTypes, profile, remoteType);
        }
        else
        {
            // If not explicit, add to all.
            controllerTypes[ControllerProfile.SH3].Add(remoteType.Name, remoteType);
            controllerTypes[ControllerProfile.SH4].Add(remoteType.Name, remoteType);
            controllerTypes[ControllerProfile.SH5].Add(remoteType.Name, remoteType);
        }
    }

    private static void AddOrUpdateController
    (
        IDictionary<ControllerProfile, Dictionary<string, Type>> controllerTypes,
        ControllerProfile profile,
        Type remoteType
    )
    {
        if (controllerTypes[profile].ContainsKey(remoteType.Name))
        {
            controllerTypes[profile][remoteType.Name] = remoteType;
        }
        else
        {
            controllerTypes[profile].Add(remoteType.Name, remoteType);
        }
    }

    private static bool IsFrameworkType(TypeInfo typeInfo)
    {
        string? typeNamespace = typeInfo.Namespace;
        return typeNamespace is not null &&
            (typeNamespace.Equals("System", StringComparison.Ordinal) ||
            typeNamespace.StartsWith("System.", StringComparison.Ordinal) ||
            typeNamespace.Equals("Microsoft", StringComparison.Ordinal) ||
            typeNamespace.StartsWith("Microsoft.", StringComparison.Ordinal));
    }

    private static void ValidateNoProperties(TypeInfo remoteType)
    {
        // No properties allowed.
        if (remoteType.GetProperties(ResolveBindingFlags).Any())
        {
            throw new NotSupportedException($"The type '{remoteType.Name}' defines one or more properties which is not supported.");
        }
    }

    private void LoadHelpText(string controllerAssemblyLocation)
    {
        if (!_fileSystem.File.Exists(controllerAssemblyLocation))
        {
            return;
        }

        string? assemblyDir = _fileSystem.Path.GetDirectoryName(controllerAssemblyLocation);
        if (assemblyDir is null || !_fileSystem.Directory.Exists(assemblyDir))
        {
            return;
        }

        string docFile = _fileSystem.Path.Combine(assemblyDir, _fileSystem.Path.GetFileNameWithoutExtension(controllerAssemblyLocation) + ".xml");
        if (!_fileSystem.File.Exists(docFile))
        {
            return;
        }

        try
        {
            using FileSystemStream fs = _fileSystem.File.OpenRead(docFile);
            var ms = new MemoryStream();
            fs.CopyTo(ms);
            ms.Position = 0;
            HelpText = new ControllerAssemblyHelpText(ms, disposeStream: true);
        }
        catch (IOException)
        {
            // Create empty instance.
            var ms = new MemoryStream();
            HelpText = new ControllerAssemblyHelpText(ms, disposeStream: true);
        }
    }
}
