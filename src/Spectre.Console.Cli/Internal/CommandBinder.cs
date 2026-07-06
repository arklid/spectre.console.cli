namespace Spectre.Console.Cli;

#if !NETSTANDARD2_0
[RequiresDynamicCode("Uses reflection-based constructor and property binding.")]
[RequiresUnreferencedCode("Uses reflection-based constructor and property binding.")]
#endif
internal static class CommandBinder
{
    public static CommandSettings Bind(CommandTree? tree, CommandInfo command, ITypeResolver resolver)
    {
        var lookup = CommandValueResolver.GetParameterValues(tree, resolver);

        if (command.SettingsFactory != null)
        {
            return CreateSettingsFromFactory(lookup, command.SettingsFactory, resolver);
        }

        var settingsType = command.SettingsType;

        // Got a constructor with at least one name corresponding to a settings?
        foreach (var constructor in settingsType.GetConstructors())
        {
            var parameters = constructor.GetParameters();
            if (parameters.Length > 0)
            {
                foreach (var parameter in parameters)
                {
                    if (lookup.HasParameterWithName(parameter.Name))
                    {
                        // Use constructor injection.
                        return CommandConstructorBinder.CreateSettings(lookup, constructor, resolver);
                    }
                }
            }
        }

        return CommandPropertyBinder.CreateSettings(lookup, settingsType, resolver);
    }

    private static CommandSettings CreateSettingsFromFactory(CommandValueLookup lookup, Func<ITypeResolver, CommandSettings> factory, ITypeResolver resolver)
    {
        var settings = factory(resolver);
        if (settings == null)
        {
            throw new InvalidOperationException("Command settings factory returned null.");
        }

        foreach (var (parameter, value) in lookup)
        {
            if (value != null)
            {
                parameter.Assign(settings, resolver, value);
            }
        }

        var validationResult = settings.Validate();
        if (!validationResult.Successful)
        {
            throw CommandRuntimeException.ValidationFailed(validationResult);
        }

        return settings;
    }
}
