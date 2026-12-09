using System.IO.Abstractions;
using System.Reflection;
using ControllerAssemblyTestTypes;
using SH3;
using SH3.First;
using SH4;
using SilentHunter.Controllers;
using Testably.Abstractions.Testing;

namespace SilentHunter.FileFormats.Dat.Controllers
{
    public sealed class ControllerAssemblyTests
    {
        [Fact]
        public void Should_register_shared_and_profile_specific_controllers_and_support_lookups()
        {
            ControllerAssembly sut = CreateSut(
                typeof(SharedController),
                typeof(ProfiledController),
                typeof(Sh4OnlyController));

            sut.Controllers.Keys.Should().BeEquivalentTo([ControllerProfile.SH3, ControllerProfile.SH4, ControllerProfile.SH5]);
            sut.TryGetControllerType(nameof(SharedController), ControllerProfile.SH4, out Type? sharedController)
                .Should()
                .BeTrue();
            sharedController.Should().Be(typeof(SharedController));
            sut.TryGetControllerType(nameof(ProfiledController), ControllerProfile.SH3, out Type? sh3Controller)
                .Should()
                .BeTrue();
            sh3Controller.Should().Be(typeof(ProfiledController));
            sut.TryGetControllerType(nameof(ProfiledController), ControllerProfile.SH4, out _).Should().BeFalse();
            sut.TryGetControllerType(nameof(Sh4OnlyController), ControllerProfile.SH4, out Type? sh4Controller)
                .Should()
                .BeTrue();
            sh4Controller.Should().Be(typeof(Sh4OnlyController));
            sut.TryGetControllerType(nameof(SharedController), ControllerProfile.Unknown, out Type? missingController)
                .Should()
                .BeFalse();
            missingController.Should().BeNull();

            sut.GetControllerProfilesByName(nameof(SharedController))
                .Should()
                .BeEquivalentTo([ControllerProfile.SH3, ControllerProfile.SH4, ControllerProfile.SH5]);
            sut.GetControllerTypesByName(nameof(SharedController))
                .Should()
                .BeEquivalentTo(
                    [typeof(SharedController), typeof(SharedController), typeof(SharedController)]);
        }

        [Fact]
        public void Should_ignore_abstract_interface_enum_and_non_controller_types()
        {
            ControllerAssembly sut = CreateSut(
                typeof(AbstractController),
                typeof(ITestInterface),
                typeof(TestEnum),
                typeof(NonController));

            sut.Controllers.Values.SelectMany(controllers => controllers).Should().BeEmpty();
        }

        [Fact]
        public void Should_use_the_last_controller_with_the_same_name_for_a_profile()
        {
            ControllerAssembly sut = CreateSut(
                typeof(DuplicateController),
                typeof(SH3.Second.DuplicateController));

            sut.TryGetControllerType(nameof(DuplicateController), ControllerProfile.SH3, out Type? controllerType)
                .Should()
                .BeTrue();
            controllerType.Should().Be(typeof(SH3.Second.DuplicateController));
        }

        [Fact]
        public void Should_reject_controller_types_that_define_properties()
        {
            Action act = () => CreateSut(typeof(ControllerWithProperty));

            act.Should()
                .Throw<NotSupportedException>()
                .WithMessage($"The type '{nameof(ControllerWithProperty)}' defines one or more properties which is not supported.");
        }

        [Fact]
        public void Should_reject_non_controller_types_that_define_properties()
        {
            Action act = () => CreateSut(typeof(NonControllerWithProperty));

            act.Should()
                .Throw<NotSupportedException>()
                .WithMessage($"The type '{nameof(NonControllerWithProperty)}' defines one or more properties which is not supported.");
        }

        [Fact]
        public void Should_load_help_text_from_the_in_memory_file_system()
        {
            var fileSystem = new MockFileSystem();
            string assemblyDirectory = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), nameof(ControllerAssemblyTests));
            fileSystem.Directory.CreateDirectory(assemblyDirectory);
            string assemblyLocation = fileSystem.Path.Combine(assemblyDirectory, "Controllers.dll");
            string helpTextLocation = fileSystem.Path.Combine(assemblyDirectory, "Controllers.xml");
            fileSystem.File.WriteAllText(assemblyLocation, string.Empty);
            fileSystem.File.WriteAllText(
                helpTextLocation,
                $"<doc><members><member name=\"T:{typeof(SharedController).FullName}\"><summary>Shared controller summary.</summary></member></members></doc>");

            ControllerAssembly sut = CreateSut(fileSystem, assemblyLocation, typeof(SharedController));

            sut.HelpText[typeof(SharedController)].Should().Be("Shared controller summary.");
        }

        [Fact]
        public void Should_dispose_help_text_when_disposed_before_it_is_loaded()
        {
            var fileSystem = new MockFileSystem();
            string assemblyDirectory = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), nameof(ControllerAssemblyTests));
            fileSystem.Directory.CreateDirectory(assemblyDirectory);
            string assemblyLocation = fileSystem.Path.Combine(assemblyDirectory, "Controllers.dll");
            string helpTextLocation = fileSystem.Path.Combine(assemblyDirectory, "Controllers.xml");
            fileSystem.File.WriteAllText(assemblyLocation, string.Empty);
            fileSystem.File.WriteAllText(
                helpTextLocation,
                $"<doc><members><member name=\"T:{typeof(SharedController).FullName}\"><summary>Shared controller summary.</summary></member></members></doc>");

            ControllerAssembly sut = CreateSut(fileSystem, assemblyLocation, typeof(SharedController));

            sut.Should().BeAssignableTo<IDisposable>();
            sut.Dispose();
            sut.Dispose();

            Action loadHelpText = () => _ = sut.HelpText[typeof(SharedController)];

            loadHelpText.Should().Throw<KeyNotFoundException>();
        }

        [Fact]
        public void Should_leave_help_text_unset_when_documentation_file_is_missing()
        {
            var fileSystem = new MockFileSystem();
            string assemblyDirectory = fileSystem.Path.Combine(fileSystem.Path.GetTempPath(), nameof(ControllerAssemblyTests));
            fileSystem.Directory.CreateDirectory(assemblyDirectory);
            string assemblyLocation = fileSystem.Path.Combine(assemblyDirectory, "Controllers.dll");
            fileSystem.File.WriteAllText(assemblyLocation, string.Empty);

            ControllerAssembly sut = CreateSut(fileSystem, assemblyLocation, typeof(SharedController));

            sut.HelpText.Should().BeNull();
            sut.Dispose();
        }

        private static ControllerAssembly CreateSut(params Type[] types)
        {
            return CreateSut(new MockFileSystem(), "controllers.dll", types);
        }

        private static ControllerAssembly CreateSut(IFileSystem fileSystem, string assemblyLocation, params Type[] types)
        {
            return new ControllerAssembly(
                () => types.Select(type => type.GetTypeInfo()),
                assemblyLocation,
                fileSystem);
        }
    }
}

namespace SH3
{
    public sealed class ProfiledController : Controller;
}

namespace SH3.First
{
    public sealed class DuplicateController : Controller;
}

namespace SH3.Second
{
    public sealed class DuplicateController : Controller;
}

namespace SH4
{
    public sealed class Sh4OnlyController : Controller;
}

namespace ControllerAssemblyTestTypes
{
    public sealed class SharedController : Controller;

    public abstract class AbstractController : Controller;

    public interface ITestInterface;

    public enum TestEnum
    {
        Value
    }

    public sealed class NonController;

    public sealed class NonControllerWithProperty
    {
        public int Value { get; set; }
    }

    public sealed class ControllerWithProperty : Controller
    {
        public int Value { get; set; }
    }
}
