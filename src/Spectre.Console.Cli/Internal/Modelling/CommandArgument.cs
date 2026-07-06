namespace Spectre.Console.Cli;

internal sealed class CommandArgument : CommandParameter, ICommandArgument
{
    public string Value { get; }
    public int Position { get; set; }

    public CommandArgument(
        Type parameterType, ParameterKind parameterKind, PropertyInfo property, string? description,
        TypeConverterAttribute? converter, DefaultValueAttribute? defaultValue,
        CommandArgumentAttribute argument, ParameterValueProviderAttribute? valueProvider,
        IEnumerable<ParameterValidationAttribute> validators)
        : this(
            parameterType,
            parameterKind,
            property,
            description,
            converter,
            defaultValue,
            argument,
            valueProvider,
            validators,
            customValueProvider: null,
            customConverter: null,
            customPairDeconstructor: null,
            customValidators: null)
    {
    }

    public CommandArgument(
        Type parameterType,
        ParameterKind parameterKind,
        PropertyInfo property,
        string? description,
        TypeConverterAttribute? converter,
        DefaultValueAttribute? defaultValue,
        CommandArgumentAttribute argument,
        ParameterValueProviderAttribute? valueProvider,
        IEnumerable<ParameterValidationAttribute> validators,
        Func<CommandParameterContext, (bool HasValue, object? Value)>? customValueProvider,
        Func<object?, object?>? customConverter,
        Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? customPairDeconstructor,
        IEnumerable<Func<CommandParameterContext, ValidationResult>>? customValidators)
            : base(parameterType, parameterKind, property, description, converter, defaultValue,
                  null, valueProvider, customValueProvider, validators, customConverter, customPairDeconstructor, customValidators, argument.IsRequired, false)
    {
        Value = argument.ValueName;
        Position = argument.Position;
    }

    public CommandArgument(
        Type parameterType,
        ParameterKind parameterKind,
        string propertyName,
        Type? declaringType,
        Action<CommandSettings, object?> setter,
        string? description,
        TypeConverterAttribute? converter,
        DefaultValueAttribute? defaultValue,
        CommandArgumentAttribute argument,
        ParameterValueProviderAttribute? valueProvider,
        IEnumerable<ParameterValidationAttribute> validators,
        Func<CommandParameterContext, (bool HasValue, object? Value)>? customValueProvider,
        Func<object?, object?>? customConverter,
        Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? customPairDeconstructor,
        IEnumerable<Func<CommandParameterContext, ValidationResult>>? customValidators)
            : base(
                parameterType,
                parameterKind,
                propertyName,
                declaringType,
                setter,
                description,
                converter,
                defaultValue,
                null,
                valueProvider,
                customValueProvider,
                validators,
                customConverter,
                customPairDeconstructor,
                customValidators,
                argument.IsRequired,
                false)
    {
        Value = argument.ValueName;
        Position = argument.Position;
    }
}
