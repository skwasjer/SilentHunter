using Microsoft.Extensions.DependencyInjection;
using SHControllers;
using SilentHunter.FileFormats.Dat.Controllers;
using SilentHunter.FileFormats.DependencyInjection;

namespace SilentHunter.FileFormats.Controllers.IntegrationTests;

public sealed class ControllerAssemblyIntegrationTests
{
    [Fact]
    public void AddSilentHunterParsers_should_load_controllers_from_precompiled_controllers_assembly()
    {
        var services = new ServiceCollection();
        services.AddSilentHunterParsers(configurer => configurer.Controllers.FromAssembly(typeof(AimCannon).Assembly));

        using ServiceProvider serviceProvider = services.BuildServiceProvider();
        IControllerAssembly controllerAssembly = serviceProvider.GetRequiredService<IControllerAssembly>();

        controllerAssembly.TryGetControllerType(nameof(AimCannon), ControllerProfile.SH3, out Type? controllerType)
            .Should()
            .BeTrue();
        controllerType.Should().Be(typeof(AimCannon));
    }
}