namespace Spectre.Console.Cli;

/// <summary>
/// Represents explicit command metadata that avoids reflective settings binding.
/// </summary>
/// <typeparam name="TSettings">The command settings type.</typeparam>
public sealed class CommandMetadata<TSettings>
    where TSettings : CommandSettings
{
    private readonly List<CommandParameter> _parameters;

    internal Func<ITypeResolver, CommandSettings> SettingsFactory { get; private set; }
    internal Func<CommandContext, CommandSettings, CancellationToken, Task<int>> ExecuteAsync { get; }
    internal IReadOnlyList<CommandParameter> Parameters => _parameters;

    /// <summary>
    /// Gets the command name.
    /// </summary>
    public string Name { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="CommandMetadata{TSettings}"/> class.
    /// </summary>
    /// <param name="name">The command name.</param>
    /// <param name="executeAsync">The command execution delegate.</param>
    public CommandMetadata(string name, Func<CommandContext, TSettings, CancellationToken, Task<int>> executeAsync)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Command name cannot be null or whitespace.", nameof(name));
        }

        Name = name;
        _parameters = new List<CommandParameter>();

        ExecuteAsync = (context, settings, cancellationToken) => executeAsync(context, (TSettings)settings, cancellationToken);
        SettingsFactory = resolver =>
            resolver.Resolve(typeof(TSettings)) as CommandSettings
            ?? throw CommandRuntimeException.CouldNotResolveType(typeof(TSettings));
    }

    /// <summary>
    /// Sets a custom settings factory used to create settings for this command.
    /// </summary>
    /// <param name="settingsFactory">The settings factory.</param>
    /// <returns>The same metadata instance so calls can be chained.</returns>
    public CommandMetadata<TSettings> WithSettingsFactory(Func<ITypeResolver, TSettings> settingsFactory)
    {
        if (settingsFactory == null)
        {
            throw new ArgumentNullException(nameof(settingsFactory));
        }

        SettingsFactory = resolver => settingsFactory(resolver);
        return this;
    }

    /// <summary>
    /// Adds an option to the command metadata.
    /// </summary>
    /// <typeparam name="TValue">The option type.</typeparam>
    /// <param name="propertyName">A logical property name used in diagnostics and constructor matching.</param>
    /// <param name="template">The option template (for example "-n|--name &lt;VALUE&gt;").</param>
    /// <param name="setter">The setter used to assign the resolved option value.</param>
    /// <param name="description">The option description.</param>
    /// <param name="defaultValue">An optional default value.</param>
    /// <param name="isRequired">Whether the option is required.</param>
    /// <param name="isHidden">Whether the option is hidden from help output.</param>
    /// <param name="valueProvider">An optional value provider that can supply a value.</param>
    /// <param name="converter">An optional converter used instead of type converters.</param>
    /// <param name="pairDeconstructor">An optional pair deconstructor used for dictionary-like options.</param>
    /// <param name="validators">Optional validators for the parameter.</param>
    /// <returns>The same metadata instance so calls can be chained.</returns>
    public CommandMetadata<TSettings> AddOption<TValue>(
        string propertyName,
        string template,
        Action<TSettings, TValue?> setter,
        string? description = null,
        object? defaultValue = null,
        bool isRequired = false,
        bool isHidden = false,
        Func<CommandParameterContext, (bool HasValue, object? Value)>? valueProvider = null,
        Func<object?, object?>? converter = null,
        Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? pairDeconstructor = null,
        params Func<CommandParameterContext, ValidationResult>[] validators)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
        {
            throw new ArgumentException("Property name cannot be null or whitespace.", nameof(propertyName));
        }

        var attribute = new CommandOptionAttribute(template, isRequired)
        {
            IsHidden = isHidden,
        };

        var parameterType = typeof(TValue);
        var option = new CommandOption(
            parameterType,
            GetOptionKind(parameterType, attribute),
            propertyName,
            typeof(TSettings),
            (settings, value) => setter((TSettings)settings, CastValue<TValue>(value)),
            description,
            converter: null,
            deconstructor: null,
            optionAttribute: attribute,
            valueProvider: null,
            validators: Array.Empty<ParameterValidationAttribute>(),
            customValueProvider: valueProvider,
            customConverter: converter,
            customPairDeconstructor: pairDeconstructor,
            customValidators: validators,
            defaultValue: defaultValue != null ? new DefaultValueAttribute(defaultValue) : null,
            valueIsOptional: attribute.ValueIsOptional);

        _parameters.Add(option);
        return this;
    }

    /// <summary>
    /// Adds an argument to the command metadata.
    /// </summary>
    /// <typeparam name="TValue">The argument type.</typeparam>
    /// <param name="propertyName">A logical property name used in diagnostics and constructor matching.</param>
    /// <param name="position">The argument position.</param>
    /// <param name="template">The argument template (for example "&lt;NAME&gt;" or "[NAME]").</param>
    /// <param name="setter">The setter used to assign the resolved argument value.</param>
    /// <param name="description">The argument description.</param>
    /// <param name="defaultValue">An optional default value.</param>
    /// <param name="valueProvider">An optional value provider that can supply a value.</param>
    /// <param name="converter">An optional converter used instead of type converters.</param>
    /// <param name="pairDeconstructor">An optional pair deconstructor used for dictionary-like options.</param>
    /// <param name="validators">Optional validators for the parameter.</param>
    /// <returns>The same metadata instance so calls can be chained.</returns>
    public CommandMetadata<TSettings> AddArgument<TValue>(
        string propertyName,
        int position,
        string template,
        Action<TSettings, TValue?> setter,
        string? description = null,
        object? defaultValue = null,
        Func<CommandParameterContext, (bool HasValue, object? Value)>? valueProvider = null,
        Func<object?, object?>? converter = null,
        Func<ITypeResolver, Type, Type, string?, (object? Key, object? Value)>? pairDeconstructor = null,
        params Func<CommandParameterContext, ValidationResult>[] validators)
    {
        if (string.IsNullOrWhiteSpace(propertyName))
        {
            throw new ArgumentException("Property name cannot be null or whitespace.", nameof(propertyName));
        }

        var argumentAttribute = new CommandArgumentAttribute(position, template);
        var parameterType = typeof(TValue);
        var argument = new CommandArgument(
            parameterType,
            GetParameterKind(parameterType),
            propertyName,
            typeof(TSettings),
            (settings, value) => setter((TSettings)settings, CastValue<TValue>(value)),
            description,
            converter: null,
            defaultValue: defaultValue != null ? new DefaultValueAttribute(defaultValue) : null,
            argumentAttribute,
            valueProvider: null,
            validators: Array.Empty<ParameterValidationAttribute>(),
            customValueProvider: valueProvider,
            customConverter: converter,
            customPairDeconstructor: pairDeconstructor,
            customValidators: validators);

        _parameters.Add(argument);
        return this;
    }

    private static ParameterKind GetOptionKind(Type type, CommandOptionAttribute attribute)
    {
        if (attribute.ValueIsOptional)
        {
            return ParameterKind.FlagWithValue;
        }

        if (type.IsPairDeconstructable())
        {
            return ParameterKind.Pair;
        }

        return GetParameterKind(type);
    }

    private static ParameterKind GetParameterKind(Type type)
    {
        if (type == typeof(bool) || type == typeof(bool?))
        {
            return ParameterKind.Flag;
        }

        if (type.IsArray)
        {
            return ParameterKind.Vector;
        }

        return ParameterKind.Scalar;
    }

    private static TValue? CastValue<TValue>(object? value)
    {
        if (value == null)
        {
            return default;
        }

        return (TValue?)value;
    }

}
