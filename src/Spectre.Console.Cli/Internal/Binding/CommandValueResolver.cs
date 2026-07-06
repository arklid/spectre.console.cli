namespace Spectre.Console.Cli;

#if !NETSTANDARD2_0
[RequiresDynamicCode("Uses reflection-based conversion and binder logic.")]
[RequiresUnreferencedCode("Uses reflection-based conversion and binder logic.")]
#endif
internal static class CommandValueResolver
{
    public static CommandValueLookup GetParameterValues(CommandTree? tree, ITypeResolver resolver)
    {
        var lookup = new CommandValueLookup();
        var binder = new CommandValueBinder(lookup);

        CommandValidator.ValidateRequiredParameters(tree);

        while (tree != null)
        {
            // Process unmapped parameters.
            foreach (var parameter in tree.Unmapped)
            {
                // Got a value provider?
                if (TryGetValueFromProvider(parameter, resolver, null, out var providerValue))
                {
                    providerValue = ConvertValue(resolver, lookup, binder, parameter, providerValue);

                    lookup.SetValue(parameter, providerValue);
                    CommandValidator.ValidateParameter(parameter, lookup, resolver);
                    continue;
                }

                if (parameter.IsFlagValue())
                {
                    // Set the flag value to an empty, not set instance.
                    var instance = Activator.CreateInstance(parameter.ParameterType);
                    lookup.SetValue(parameter, instance);
                }
                else
                {
                    // Is this an option with a default value?
                    if (parameter.DefaultValue != null)
                    {
                        var value = parameter.DefaultValue?.Value;
                        value = ConvertValue(resolver, lookup, binder, parameter, value);

                        binder.Bind(parameter, resolver, value);
                        CommandValidator.ValidateParameter(parameter, lookup, resolver);
                    }
                    else if (Nullable.GetUnderlyingType(parameter.ParameterType) != null ||
                             !parameter.ParameterType.IsValueType)
                    {
                        lookup.SetValue(parameter, null);
                    }
                }
            }

            // Process mapped parameters.
            foreach (var mapped in tree.Mapped)
            {
                if (mapped.Parameter.WantRawValue)
                {
                    // Just try to assign the raw value.
                    binder.Bind(mapped.Parameter, resolver, mapped.Value);
                }
                else
                {
                    if (mapped.Parameter.IsFlagValue() && mapped.Value == null)
                    {
                        if (mapped.Parameter is CommandOption { DefaultValue: not null } option)
                        {
                            // Set the default value.
                            binder.Bind(mapped.Parameter, resolver, option.DefaultValue?.Value);
                        }
                        else
                        {
                            // Set the flag but not the value.
                            binder.Bind(mapped.Parameter, resolver, null);
                        }
                    }
                    else
                    {
                        object? value;
                        var converter = GetConverter(lookup, binder, resolver, mapped.Parameter);
                        var mappedValue = mapped.Value ?? string.Empty;
                        try
                        {
                            value = converter.ConvertFrom(mappedValue);
                        }
                        catch (Exception exception) when (exception is not CommandRuntimeException)
                        {
                            var typeConverter = converter.TypeConverter ?? TypeDescriptor.GetConverter(mapped.Parameter.ParameterType);
                            throw CommandRuntimeException.ConversionFailed(mapped, typeConverter, exception);
                        }

                        // Assign the value to the parameter.
                        binder.Bind(mapped.Parameter, resolver, value);
                    }
                }

                // Got a value provider?
                if (TryGetValueFromProvider(mapped.Parameter, resolver, mapped.Value, out var providedResult))
                {
                    lookup.SetValue(mapped.Parameter, providedResult);
                }

                CommandValidator.ValidateParameter(mapped.Parameter, lookup, resolver);
            }

            tree = tree.Next;
        }

        return lookup;
    }

    private static bool TryGetValueFromProvider(CommandParameter parameter, ITypeResolver resolver, string? rawValue, out object? result)
    {
        var context = new CommandParameterContext(parameter, resolver, rawValue);

        if (parameter.CustomValueProvider != null)
        {
            var provided = parameter.CustomValueProvider(context);
            result = provided.Value;
            return provided.HasValue;
        }

        if (parameter.ValueProvider != null)
        {
            return parameter.ValueProvider.TryGetValue(context, out result);
        }

        result = default;
        return false;
    }

    private static object? ConvertValue(ITypeResolver resolver, CommandValueLookup lookup, CommandValueBinder binder, CommandParameter parameter, object? result)
    {
        if (result != null && result.GetType() != parameter.ParameterType)
        {
            var converter = GetConverter(lookup, binder, resolver, parameter);
            result = result is Array array ? ConvertArray(array, converter) : converter.ConvertFrom(result);
        }

        return result;
    }

    private static Array ConvertArray(Array sourceArray, SmartConverter converter)
    {
        Array? targetArray = null;
        for (var i = 0; i < sourceArray.Length; i++)
        {
            var item = sourceArray.GetValue(i);
            if (item != null)
            {
                var converted = converter.ConvertFrom(item);
                if (converted != null)
                {
                    targetArray ??= Array.CreateInstance(converted.GetType(), sourceArray.Length);
                    targetArray.SetValue(converted, i);
                }
            }
        }

        return targetArray ?? sourceArray;
    }

    [SuppressMessage("Style", "IDE0019:Use pattern matching", Justification = "It's OK")]
    private static SmartConverter GetConverter(CommandValueLookup lookup, CommandValueBinder binder, ITypeResolver resolver, CommandParameter parameter)
    {
        if (parameter.CustomConverter != null)
        {
            var converterType = parameter.ParameterType;
            if (parameter.ParameterType.IsArray)
            {
                var elementType = parameter.ParameterType.GetElementType();
                if (elementType == null)
                {
                    throw new InvalidOperationException("Could not get element type");
                }

                converterType = elementType;
            }

            return new SmartConverter(parameter.CustomConverter, converterType);
        }

        if (parameter.Converter == null)
        {
            if (parameter.ParameterType.IsArray)
            {
                // Return a converter for each array item (not the whole array)
                var elementType = parameter.ParameterType.GetElementType();
                if (elementType == null)
                {
                    throw new InvalidOperationException("Could not get element type");
                }

                return new SmartConverter(TypeDescriptor.GetConverter(elementType), elementType);
            }

            if (parameter.IsFlagValue())
            {
                // Is the optional value instantiated?
                var value = lookup.GetValue(parameter) as IFlagValue;
                if (value == null)
                {
                    // Try to assign it with a null value.
                    // This will create the optional value instance without a value.
                    binder.Bind(parameter, resolver, null);
                    value = lookup.GetValue(parameter) as IFlagValue;
                    if (value == null)
                    {
                        throw new InvalidOperationException("Could not initialize optional value.");
                    }
                }

                // Return a converter for the flag element type.
                return new SmartConverter(TypeDescriptor.GetConverter(value.Type), value.Type);
            }

            return new SmartConverter(TypeDescriptor.GetConverter(parameter.ParameterType), parameter.ParameterType);
        }

        var type = Type.GetType(parameter.Converter.ConverterTypeName);
        if (type == null || resolver.Resolve(type) is not TypeConverter typeConverter)
        {
            throw CommandRuntimeException.NoConverterFound(parameter);
        }

        return new SmartConverter(typeConverter, type);
    }

    /// <summary>
    /// Convert inputs using the given <see cref="TypeConverter"/> and fallback to finding a constructor taking a single argument of the input type.
    /// </summary>
    private readonly ref struct SmartConverter
    {
        private readonly Func<object?, object?>? _customConverter;

        public SmartConverter(Func<object?, object?> customConverter, Type type)
        {
            _customConverter = customConverter ?? throw new ArgumentNullException(nameof(customConverter));
            TypeConverter = null;
            Type = type;
        }

        public SmartConverter(TypeConverter typeConverter, Type type)
        {
            _customConverter = null;
            TypeConverter = typeConverter;
            Type = type;
        }

        public TypeConverter? TypeConverter { get; }
        private Type Type { get; }

        public object? ConvertFrom(object input)
        {
            if (_customConverter != null)
            {
                return _customConverter(input);
            }

            if (TypeConverter == null)
            {
                throw new InvalidOperationException("Could not get converter.");
            }

            try
            {
                return TypeConverter.ConvertFrom(null, CultureInfo.InvariantCulture, input);
            }
            catch (NotSupportedException)
            {
                var constructor = Type.GetConstructor(BindingFlags.Public | BindingFlags.Instance, null, [input.GetType()
                ], null);
                if (constructor == null)
                {
                    throw;
                }

                return constructor.Invoke([input]);
            }
        }
    }
}
