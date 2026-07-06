namespace Spectre.Console.Cli;

internal abstract class CommandParameter : ICommandParameterInfo, ICommandParameter
{
    public Guid Id { get; }
    public Type ParameterType { get; }
    public ParameterKind ParameterKind { get; }
    public PropertyInfo? Property { get; }
    public string PropertyName { get; }
    public Type? DeclaringType { get; }
    public string? Description { get; }
    public DefaultValueAttribute? DefaultValue { get; }
    public TypeConverterAttribute? Converter { get; }
    public PairDeconstructorAttribute? PairDeconstructor { get; }
    public List<ParameterValidationAttribute> Validators { get; }
    public List<Func<CommandParameterContext, ValidationResult>> CustomValidators { get; }
    public Func<object?, object?>? CustomConverter { get; }
    public Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? CustomPairDeconstructor { get; }
    public Func<CommandParameterContext, (bool HasValue, object? Value)>? CustomValueProvider { get; }
    public ParameterValueProviderAttribute? ValueProvider { get; }
    public bool IsRequired { get; set; }
    public bool IsHidden { get; }
    public bool CanAssign { get; }

    private readonly Action<CommandSettings, object?>? _setter;
    private readonly Func<CommandSettings, object?>? _getter;

    public virtual bool WantRawValue => ParameterType.IsPairDeconstructable()
        && (PairDeconstructor != null || Converter == null);

    public bool IsFlag => ParameterKind == ParameterKind.Flag;

    protected CommandParameter(
        Type parameterType, ParameterKind parameterKind, PropertyInfo property,
        string? description, TypeConverterAttribute? converter,
        DefaultValueAttribute? defaultValue,
        PairDeconstructorAttribute? deconstructor,
        ParameterValueProviderAttribute? valueProvider,
        Func<CommandParameterContext, (bool HasValue, object? Value)>? customValueProvider,
        IEnumerable<ParameterValidationAttribute> validators,
        Func<object?, object?>? customConverter,
        Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? customPairDeconstructor,
        IEnumerable<Func<CommandParameterContext, ValidationResult>>? customValidators,
        bool required,
        bool isHidden)
        : this(
            parameterType,
            parameterKind,
            property,
            property.Name,
            property.DeclaringType,
            (settings, value) => property.SetValue(settings, value),
            settings => property.GetValue(settings),
            description,
            converter,
            defaultValue,
            deconstructor,
            valueProvider,
            customValueProvider,
            validators,
            customConverter,
            customPairDeconstructor,
            customValidators,
            required,
            isHidden,
            property.SetMethod != null)
    {
    }

    protected CommandParameter(
        Type parameterType,
        ParameterKind parameterKind,
        string propertyName,
        Type? declaringType,
        Action<CommandSettings, object?> setter,
        string? description,
        TypeConverterAttribute? converter,
        DefaultValueAttribute? defaultValue,
        PairDeconstructorAttribute? deconstructor,
        ParameterValueProviderAttribute? valueProvider,
        Func<CommandParameterContext, (bool HasValue, object? Value)>? customValueProvider,
        IEnumerable<ParameterValidationAttribute> validators,
        Func<object?, object?>? customConverter,
        Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? customPairDeconstructor,
        IEnumerable<Func<CommandParameterContext, ValidationResult>>? customValidators,
        bool required,
        bool isHidden)
        : this(
            parameterType,
            parameterKind,
            null,
            propertyName,
            declaringType,
            setter,
            null,
            description,
            converter,
            defaultValue,
            deconstructor,
            valueProvider,
            customValueProvider,
            validators,
            customConverter,
            customPairDeconstructor,
            customValidators,
            required,
            isHidden,
            true)
    {
    }

    private CommandParameter(
        Type parameterType,
        ParameterKind parameterKind,
        PropertyInfo? property,
        string propertyName,
        Type? declaringType,
        Action<CommandSettings, object?>? setter,
        Func<CommandSettings, object?>? getter,
        string? description,
        TypeConverterAttribute? converter,
        DefaultValueAttribute? defaultValue,
        PairDeconstructorAttribute? deconstructor,
        ParameterValueProviderAttribute? valueProvider,
        Func<CommandParameterContext, (bool HasValue, object? Value)>? customValueProvider,
        IEnumerable<ParameterValidationAttribute> validators,
        Func<object?, object?>? customConverter,
        Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? customPairDeconstructor,
        IEnumerable<Func<CommandParameterContext, ValidationResult>>? customValidators,
        bool required,
        bool isHidden,
        bool canAssign)
    {
        Id = Guid.NewGuid();
        ParameterType = parameterType;
        ParameterKind = parameterKind;
        Property = property;
        PropertyName = propertyName;
        DeclaringType = declaringType;
        _setter = setter;
        _getter = getter;
        Description = description;
        Converter = converter;
        DefaultValue = defaultValue;
        PairDeconstructor = deconstructor;
        ValueProvider = valueProvider;
        CustomValueProvider = customValueProvider;
        Validators = new List<ParameterValidationAttribute>(validators);
        CustomValidators = customValidators != null
            ? new List<Func<CommandParameterContext, ValidationResult>>(customValidators)
            : new List<Func<CommandParameterContext, ValidationResult>>();
        CustomConverter = customConverter;
        CustomPairDeconstructor = customPairDeconstructor;
        IsRequired = required;
        IsHidden = isHidden;
        CanAssign = canAssign;
    }

    public bool IsFlagValue()
    {
        return typeof(IFlagValue).IsAssignableFrom(ParameterType);
    }

    public bool HaveSameBackingPropertyAs(CommandParameter other)
    {
        return CommandParameterComparer.ByBackingProperty.Equals(this, other);
    }

#if !NETSTANDARD2_0
    [RequiresDynamicCode("Uses runtime generic activation for pair and flag assignment.")]
    [RequiresUnreferencedCode("Uses runtime generic activation for pair and flag assignment.")]
#endif
    public void Assign(CommandSettings settings, ITypeResolver resolver, object? value)
    {
        if (!CanAssign)
        {
            return;
        }

        // Is the property pair deconstructable?
        // TODO: This needs to be better defined
        if (ParameterType.IsPairDeconstructable() && WantRawValue)
        {
            if (value is IMultiMap)
            {
                SetAssignedValue(settings, value);
                return;
            }

            var genericTypes = ParameterType.GetGenericArguments();

            var multimap = (IMultiMap?)GetAssignedValue(settings);
            if (multimap == null)
            {
                multimap = Activator.CreateInstance(typeof(MultiMap<,>).MakeGenericType(genericTypes[0], genericTypes[1])) as IMultiMap;
                if (multimap == null)
                {
                    throw new InvalidOperationException("Could not create multimap");
                }
            }

            // Create deconstructor.
            if (CustomPairDeconstructor != null)
            {
                var pair = CustomPairDeconstructor(resolver, genericTypes[0], genericTypes[1], value as string);
                if (pair.Key != null)
                {
                    multimap.Add(pair);
                }

                value = multimap;
                SetAssignedValue(settings, value);
                return;
            }

            var deconstructorType = PairDeconstructor?.Type ?? typeof(DefaultPairDeconstructor);
            if (!(resolver.Resolve(deconstructorType) is IPairDeconstructor deconstructor))
            {
                if (!(Activator.CreateInstance(deconstructorType) is IPairDeconstructor activatedDeconstructor))
                {
                    throw new InvalidOperationException($"Could not create pair deconstructor.");
                }

                deconstructor = activatedDeconstructor;
            }

            // Deconstruct and add to multimap.
            var deconstructedPair = deconstructor.Deconstruct(resolver, genericTypes[0], genericTypes[1], value as string);
            if (deconstructedPair.Key != null)
            {
                multimap.Add(deconstructedPair);
            }

            value = multimap;
        }
        else if (ParameterType.IsArray)
        {
            if (value is Array)
            {
                SetAssignedValue(settings, value);
                return;
            }

            // Add a new item to the array
            var array = (Array?)GetAssignedValue(settings);
            Array newArray;

            var elementType = ParameterType.GetElementType();
            if (elementType == null)
            {
                throw new InvalidOperationException("Could not get property type.");
            }

            if (array == null)
            {
                newArray = Array.CreateInstance(elementType, 1);
            }
            else
            {
                newArray = Array.CreateInstance(elementType, array.Length + 1);
                array.CopyTo(newArray, 0);
            }

            newArray.SetValue(value, newArray.Length - 1);
            value = newArray;
        }
        else if (IsFlagValue())
        {
            var flagValue = (IFlagValue?)GetAssignedValue(settings);
            if (flagValue == null)
            {
                flagValue = (IFlagValue?)Activator.CreateInstance(ParameterType);
                if (flagValue == null)
                {
                    throw new InvalidOperationException("Could not create flag value.");
                }
            }

            if (value != null)
            {
                // Null means set, but not with a valid value.
                flagValue.Value = value;
            }

            // If the parameter was mapped, then it's set.
            flagValue.IsSet = true;

            value = flagValue;
        }

        SetAssignedValue(settings, value);
    }

    internal void AssignAot(CommandSettings settings, object? value)
    {
        if (!CanAssign)
        {
            return;
        }

        if (ParameterKind == ParameterKind.Pair)
        {
            if (value is IMultiMap)
            {
                SetAssignedValue(settings, value);
                return;
            }

            throw new CommandConfigurationException(
                $"Pair options are not supported in AOT metadata-only mode for '{PropertyName}'.");
        }

        if (ParameterKind == ParameterKind.FlagWithValue && IsFlagValue())
        {
            throw new CommandConfigurationException(
                $"IFlagValue options are not supported in AOT metadata-only mode for '{PropertyName}'.");
        }

        if (ParameterType.IsArray)
        {
            if (value is Array array)
            {
                SetAssignedValue(settings, array);
                return;
            }

            var current = GetAssignedValue(settings) as Array;
            var elementType = ParameterType.GetElementType();
            if (elementType == null)
            {
                throw new InvalidOperationException("Could not get array element type.");
            }

            if (current == null)
            {
                var created = Array.CreateInstance(elementType, 1);
                created.SetValue(value, 0);
                SetAssignedValue(settings, created);
                return;
            }

            var next = Array.CreateInstance(elementType, current.Length + 1);
            current.CopyTo(next, 0);
            next.SetValue(value, next.Length - 1);
            SetAssignedValue(settings, next);
            return;
        }

        SetAssignedValue(settings, value);
    }

    public object? Get(CommandSettings settings)
    {
        return GetAssignedValue(settings);
    }

    private object? GetAssignedValue(CommandSettings settings)
    {
        return _getter != null ? _getter(settings) : Property?.GetValue(settings);
    }

    private void SetAssignedValue(CommandSettings settings, object? value)
    {
        if (_setter != null)
        {
            _setter(settings, value);
            return;
        }

        Property?.SetValue(settings, value);
    }
}
