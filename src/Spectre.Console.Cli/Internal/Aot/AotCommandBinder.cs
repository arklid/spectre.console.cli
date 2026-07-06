namespace Spectre.Console.Cli;

internal static class AotCommandBinder
{
    public static CommandSettings Bind(CommandTree? tree, CommandInfo command, ITypeResolver resolver)
    {
        if (command.SettingsFactory == null)
        {
            throw new CommandConfigurationException(
                $"AOT mode requires explicit metadata settings factories. Command '{command.Name}' is missing one.");
        }

        var settings = command.SettingsFactory(resolver);
        if (settings == null)
        {
            throw new CommandRuntimeException("Settings factory returned null.");
        }

        var lookup = AotCommandValueResolver.GetParameterValues(tree, resolver);
        foreach (var (parameter, value) in lookup)
        {
            parameter.AssignAot(settings, value);
        }

        var validationResult = settings.Validate();
        if (!validationResult.Successful)
        {
            throw CommandRuntimeException.ValidationFailed(validationResult);
        }

        return settings;
    }
}
