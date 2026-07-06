namespace Spectre.Console.Cli;

internal static class AotCommandValueResolver
{
    public static CommandValueLookup GetParameterValues(CommandTree? tree, ITypeResolver resolver)
    {
        var lookup = new CommandValueLookup();

        CommandValidator.ValidateRequiredParameters(tree);

        while (tree != null)
        {
            foreach (var parameter in tree.Unmapped)
            {
                if (TryGetValueFromProvider(parameter, resolver, null, out var providerValue))
                {
                    lookup.SetValue(parameter, providerValue);
                    CommandValidator.ValidateParameter(parameter, lookup, resolver);
                    continue;
                }

                if (parameter.DefaultValue != null)
                {
                    var convertedDefault = ConvertValue(parameter, parameter.DefaultValue.Value);
                    lookup.SetValue(parameter, convertedDefault);
                    CommandValidator.ValidateParameter(parameter, lookup, resolver);
                    continue;
                }

                if (Nullable.GetUnderlyingType(parameter.ParameterType) != null || !parameter.ParameterType.IsValueType)
                {
                    lookup.SetValue(parameter, null);
                }
            }

            foreach (var mapped in tree.Mapped)
            {
                object? value;
                if (TryGetValueFromProvider(mapped.Parameter, resolver, mapped.Value, out var provided))
                {
                    value = provided;
                }
                else
                {
                    value = ConvertMappedValue(mapped.Parameter, mapped.Value);
                }

                if (mapped.Parameter.ParameterKind == ParameterKind.Vector)
                {
                    value = AppendVectorValue(lookup, mapped.Parameter, value as Array);
                }

                lookup.SetValue(mapped.Parameter, value);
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

    private static object? ConvertMappedValue(CommandParameter parameter, string? raw)
    {
        if (parameter.WantRawValue)
        {
            return raw;
        }

        var source = raw;
        if (source == null && parameter.ParameterKind == ParameterKind.Flag)
        {
            source = "true";
        }

        return ConvertValue(parameter, source);
    }

    private static object? ConvertValue(CommandParameter parameter, object? value)
    {
        if (parameter.CustomConverter != null)
        {
            return parameter.CustomConverter(value);
        }

        if (value == null)
        {
            return null;
        }

        var targetType = parameter.ParameterType;
        if (targetType.IsArray)
        {
            var elementType = targetType.GetElementType();
            if (elementType == null)
            {
                throw new CommandRuntimeException("Could not resolve array element type.");
            }

            if (value is Array sourceArray)
            {
                var array = Array.CreateInstance(elementType, sourceArray.Length);
                for (var i = 0; i < sourceArray.Length; i++)
                {
                    array.SetValue(ConvertPrimitive(elementType, sourceArray.GetValue(i)), i);
                }

                return array;
            }

            var single = Array.CreateInstance(elementType, 1);
            single.SetValue(ConvertPrimitive(elementType, value), 0);
            return single;
        }

        return ConvertPrimitive(targetType, value);
    }

    private static object? ConvertPrimitive(Type targetType, object? value)
    {
        if (value == null)
        {
            return null;
        }

        var unwrappedType = Nullable.GetUnderlyingType(targetType) ?? targetType;
        if (unwrappedType == typeof(string))
        {
            return value.ToString();
        }

        if (unwrappedType == typeof(bool))
        {
            return value switch
            {
                bool b => b,
                string s => bool.Parse(s),
                _ => Convert.ToBoolean(value),
            };
        }

        if (unwrappedType.IsEnum)
        {
            return Enum.Parse(unwrappedType, value.ToString() ?? string.Empty, ignoreCase: true);
        }

        return Convert.ChangeType(value, unwrappedType);
    }

    private static Array? AppendVectorValue(CommandValueLookup lookup, CommandParameter parameter, Array? incoming)
    {
        if (incoming == null)
        {
            return lookup.GetValue(parameter) as Array;
        }

        var current = lookup.GetValue(parameter) as Array;
        if (current == null)
        {
            return incoming;
        }

        var elementType = parameter.ParameterType.GetElementType();
        if (elementType == null)
        {
            throw new CommandRuntimeException("Could not resolve array element type.");
        }

        var combined = Array.CreateInstance(elementType, current.Length + incoming.Length);
        current.CopyTo(combined, 0);
        incoming.CopyTo(combined, current.Length);
        return combined;
    }
}
