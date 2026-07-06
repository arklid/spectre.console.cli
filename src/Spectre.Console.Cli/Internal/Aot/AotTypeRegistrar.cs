namespace Spectre.Console.Cli;

internal sealed class AotTypeRegistrar : ITypeRegistrar
{
    private readonly Dictionary<Type, List<Lazy<object>>> _registrations = new();

    public void Register(Type service, Type implementation)
    {
        throw new CommandConfigurationException(
            $"AOT mode does not support reflective registration of '{implementation.FullName}'. " +
            "Use RegisterInstance/RegisterLazy or metadata settings factories.");
    }

    public void RegisterInstance(Type service, object implementation)
    {
        if (service == null)
        {
            throw new ArgumentNullException(nameof(service));
        }

        if (implementation == null)
        {
            throw new ArgumentNullException(nameof(implementation));
        }

        AddRegistration(service, new Lazy<object>(() => implementation));
    }

    public void RegisterLazy(Type service, Func<object> factory)
    {
        if (service == null)
        {
            throw new ArgumentNullException(nameof(service));
        }

        if (factory == null)
        {
            throw new ArgumentNullException(nameof(factory));
        }

        AddRegistration(service, new Lazy<object>(factory));
    }

    public ITypeResolver Build()
    {
        var snapshot = _registrations.ToDictionary(
            pair => pair.Key,
            pair => pair.Value.ToList());

        return new Resolver(snapshot);
    }

    private void AddRegistration(Type service, Lazy<object> value)
    {
        if (!_registrations.TryGetValue(service, out var values))
        {
            values = new List<Lazy<object>>();
            _registrations[service] = values;
        }

        values.Add(value);
    }

    private sealed class Resolver : ITypeResolver
    {
        private readonly Dictionary<Type, List<Lazy<object>>> _registrations;

        public Resolver(Dictionary<Type, List<Lazy<object>>> registrations)
        {
            _registrations = registrations;
        }

        public object? Resolve(Type? type)
        {
            if (type == null)
            {
                return null;
            }

            if (type.IsGenericType && type.GetGenericTypeDefinition() == typeof(IEnumerable<>))
            {
                var elementType = type.GenericTypeArguments[0];
                if (!_registrations.TryGetValue(elementType, out var values))
                {
                    return Array.CreateInstance(elementType, 0);
                }

                var result = Array.CreateInstance(elementType, values.Count);
                for (var index = 0; index < values.Count; index++)
                {
                    result.SetValue(values[index].Value, index);
                }

                return result;
            }

            if (_registrations.TryGetValue(type, out var registrations) && registrations.Count > 0)
            {
                return registrations.Last().Value;
            }

            return null;
        }
    }
}
