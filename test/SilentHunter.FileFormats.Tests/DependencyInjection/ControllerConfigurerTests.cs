using System.Reflection;
using Microsoft.Extensions.DependencyInjection;
using SilentHunter.FileFormats.Dat.Controllers;
using Testably.Abstractions.Testing;

namespace SilentHunter.FileFormats.DependencyInjection;

public sealed class ControllerConfigurerTests
{
    [Fact]
    public void FromAssembly_should_resolve_ControllerAssembly_as_a_concrete_type()
    {
        ControllerAssembly controllerAssembly = CreateControllerAssembly();
        using ServiceProvider services = new ServiceCollection()
            .AddSilentHunterParsers(configurer => configurer.Controllers.FromAssembly(controllerAssembly))
            .BuildServiceProvider();

        // Act
        ControllerAssembly actual = services.GetRequiredService<ControllerAssembly>();

        // Assert
        actual.Should().BeSameAs(controllerAssembly);
        services.GetRequiredService<IControllerAssembly>().Should().BeSameAs(actual);
    }

    [Fact]
    public void FromAssembly_factory_should_share_the_concrete_singleton_with_IControllerAssembly()
    {
        int factoryCallCount = 0;
        using ServiceProvider services = new ServiceCollection()
            .AddSilentHunterParsers(configurer => configurer.Controllers.FromAssembly(_ =>
            {
                factoryCallCount++;
                return CreateControllerAssembly();
            }))
            .BuildServiceProvider();

        // Act
        ControllerAssembly actual = services.GetRequiredService<ControllerAssembly>();
        IControllerAssembly actualInterface = services.GetRequiredService<IControllerAssembly>();

        // Assert
        actualInterface.Should().BeSameAs(actual);
        factoryCallCount.Should().Be(1);
    }

    private static ControllerAssembly CreateControllerAssembly()
    {
        return new ControllerAssembly(
            () => Enumerable.Empty<TypeInfo>(),
            "controllers.dll",
            new MockFileSystem());
    }
}