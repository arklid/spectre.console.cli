namespace Spectre.Console.Cli;

internal sealed class CommandOption : CommandParameter, ICommandOption
{
    public IReadOnlyList<string> LongNames { get; }
    public IReadOnlyList<string> ShortNames { get; }
    public string? ValueName { get; }
    public bool ValueIsOptional { get; }
    public bool IsShadowed { get; set; }

    public CommandOption(
        Type parameterType, ParameterKind parameterKind, PropertyInfo property, string? description,
        TypeConverterAttribute? converter, PairDeconstructorAttribute? deconstructor,
        CommandOptionAttribute optionAttribute, ParameterValueProviderAttribute? valueProvider,
        IEnumerable<ParameterValidationAttribute> validators,
        Func<CommandParameterContext, (bool HasValue, object? Value)>? customValueProvider,
        Func<object?, object?>? customConverter,
        Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? customPairDeconstructor,
        IEnumerable<Func<CommandParameterContext, ValidationResult>>? customValidators,
        DefaultValueAttribute? defaultValue, bool valueIsOptional)
        : base(parameterType, parameterKind, property, description, converter,
            defaultValue, deconstructor, valueProvider, customValueProvider, validators, customConverter, customPairDeconstructor, customValidators,
            optionAttribute.IsRequired, optionAttribute.IsHidden)
    {
        LongNames = optionAttribute.LongNames;
        ShortNames = optionAttribute.ShortNames;
        ValueName = optionAttribute.ValueName;
        ValueIsOptional = valueIsOptional;
    }

    public CommandOption(
        Type parameterType,
        ParameterKind parameterKind,
        string propertyName,
        Type? declaringType,
        Action<CommandSettings, object?> setter,
        string? description,
        TypeConverterAttribute? converter,
        PairDeconstructorAttribute? deconstructor,
        CommandOptionAttribute optionAttribute,
        ParameterValueProviderAttribute? valueProvider,
        IEnumerable<ParameterValidationAttribute> validators,
        Func<CommandParameterContext, (bool HasValue, object? Value)>? customValueProvider,
        Func<object?, object?>? customConverter,
        Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? customPairDeconstructor,
        IEnumerable<Func<CommandParameterContext, ValidationResult>>? customValidators,
        DefaultValueAttribute? defaultValue,
        bool valueIsOptional)
        : base(
            parameterType,
            parameterKind,
            propertyName,
            declaringType,
            setter,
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
            optionAttribute.IsRequired,
            optionAttribute.IsHidden)
    {
        LongNames = optionAttribute.LongNames;
        ShortNames = optionAttribute.ShortNames;
        ValueName = optionAttribute.ValueName;
        ValueIsOptional = valueIsOptional;
    }

    public string GetOptionName()
    {
        return LongNames.Count > 0 ? LongNames[0] : ShortNames[0];
    }
}
