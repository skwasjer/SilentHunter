using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using SilentHunter.FileFormats.Dat.Controllers;

namespace SilentHunter.FileFormats.DependencyInjection;

/// <summary>
/// Configures how controller types are loaded.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public class ControllerConfigurer : IServiceCollectionProvider
{
    private readonly SilentHunterParsersConfigurer _configurer;
    private readonly IServiceCollection _serviceCollection;

    internal ControllerConfigurer(SilentHunterParsersConfigurer configurer)
    {
        _configurer = configurer;
        _serviceCollection = ((IServiceCollectionProvider)_configurer).ServiceCollection;
    }

    [EditorBrowsable(EditorBrowsableState.Never)]
    IServiceCollection IServiceCollectionProvider.ServiceCollection { get => _serviceCollection; }

    /// <summary>
    /// Loads controller types from specified <paramref name="assembly" />.
    /// </summary>
    /// <param name="assembly">The assembly to load controller types from.</param>
    public SilentHunterParsersConfigurer FromAssembly(Assembly assembly)
    {
        return FromAssembly(new ControllerAssembly(assembly));
    }

    /// <summary>
    /// Loads controller types from specified <paramref name="controllerAssembly" />.
    /// </summary>
    /// <param name="controllerAssembly">The assembly to load controller types from.</param>
    public SilentHunterParsersConfigurer FromAssembly<T>(T controllerAssembly)
        where T : IControllerAssembly
    {
        return FromAssembly(() => controllerAssembly);
    }

    /// <summary>
    /// Loads controller types from specified <paramref name="controllerAssembly" />.
    /// </summary>
    /// <param name="controllerAssembly">The assembly to load controller types from.</param>
    public SilentHunterParsersConfigurer FromAssembly<T>(Func<T> controllerAssembly)
        where T : IControllerAssembly
    {
        return FromAssembly(_ => controllerAssembly());
    }

    /// <summary>
    /// Loads controller types from specified <paramref name="controllerAssembly" />.
    /// </summary>
    /// <param name="controllerAssembly">The assembly to load controller types from.</param>
    public SilentHunterParsersConfigurer FromAssembly<T>(Func<IServiceProvider, T> controllerAssembly)
        where T : IControllerAssembly
    {
        // TODO: eventually, remove the concrete registration.
        _serviceCollection.TryAddSingleton(typeof(T), s => controllerAssembly(s));

        _serviceCollection.TryAddSingleton<IControllerAssembly>(s => s.GetRequiredService<T>());
        _serviceCollection.TryAddSingleton(s => s.GetRequiredService<IControllerAssembly>().HelpText);

        return _configurer;
    }
}
