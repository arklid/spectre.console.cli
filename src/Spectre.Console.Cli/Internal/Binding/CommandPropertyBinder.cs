namespace Spectre.Console.Cli;

#if !NETSTANDARD2_0
[RequiresDynamicCode("Uses reflection-based property binding.")]
[RequiresUnreferencedCode("Uses reflection-based property binding.")]
#endif
internal static class CommandPropertyBinder
{
    public static CommandSettings CreateSettings(CommandValueLookup lookup, Type settingsType, ITypeResolver resolver)
    {
        var settings = CreateSettings(resolver, settingsType);

        foreach (var (parameter, value) in lookup)
        {
            if (value != null)
            {
                parameter.Assign(settings, resolver, value);
            }
        }

        // Validate the settings.
        var validationResult = settings.Validate();
        if (!validationResult.Successful)
        {
            throw CommandRuntimeException.ValidationFailed(validationResult);
        }

        return settings;
    }

    private static CommandSettings CreateSettings(ITypeResolver resolver, Type settingsType)
    {
        if (resolver.Resolve(settingsType) is CommandSettings settings)
        {
            return settings;
        }

        if (Activator.CreateInstance(settingsType) is CommandSettings instance)
        {
            return instance;
        }

        throw CommandParseException.CouldNotCreateSettings(settingsType);
    }
}
