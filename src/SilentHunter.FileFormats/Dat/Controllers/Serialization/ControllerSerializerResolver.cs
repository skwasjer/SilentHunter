using System.Diagnostics;

namespace SilentHunter.FileFormats.Dat.Controllers.Serialization;

internal sealed class ControllerSerializerResolver
{
    [DebuggerDisplay("{ControllerType.Name,nq}, HasInstance = {_instance != null,nq}")]
    public sealed class Mapping
    {
        private IControllerSerializer? _instance;
        private Func<IControllerSerializer>? _implementationFactory;

        public Type ControllerType { get; set; } = null!;
        public Func<IControllerSerializer> ImplementationFactory
        {
            set => _implementationFactory = value;
        }

        public IControllerSerializer GetOrCreate()
        {
            if (_implementationFactory is null)
            {
                throw new InvalidOperationException($"No serializer registered for controller type {ControllerType.FullName}.");
            }

            return _instance ??= _implementationFactory();
        }
    }

    private readonly List<Mapping> _serializerMappings;

    public ControllerSerializerResolver(IEnumerable<Mapping> mappings)
    {
        if (mappings is null)
        {
            throw new ArgumentNullException(nameof(mappings));
        }

        _serializerMappings = [.. mappings];
    }

    public IControllerSerializer GetSerializer(Type controllerType)
    {
        if (controllerType is null)
        {
            throw new ArgumentNullException(nameof(controllerType));
        }

        Mapping? mapping = _serializerMappings.FirstOrDefault(m => m.ControllerType.IsAssignableFrom(controllerType));
        if (mapping is not null)
        {
            return mapping.GetOrCreate();
        }

        throw new InvalidOperationException($"No serializer registered for controller type {controllerType.Name}.");
    }
}
