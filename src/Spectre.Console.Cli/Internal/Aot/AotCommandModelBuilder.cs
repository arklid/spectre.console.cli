namespace Spectre.Console.Cli;

internal static class AotCommandModelBuilder
{
    public static CommandModel Build(IConfiguration configuration)
    {
        var result = new List<CommandInfo>();
        foreach (var command in configuration.Commands)
        {
            result.Add(Build(null, command));
        }

        if (configuration.DefaultCommand != null)
        {
            configuration.DefaultCommand.Examples.AddRange(configuration.Examples);
            result.Add(Build(null, configuration.DefaultCommand));
        }

        var model = new CommandModel(configuration.Settings, result, configuration.Examples);
        CommandModelValidator.Validate(model, configuration.Settings);
        return model;
    }

    private static CommandInfo Build(CommandInfo? parent, ConfiguredCommand command)
    {
        var info = new CommandInfo(parent, command);
        foreach (var childCommand in command.Children)
        {
            var child = Build(info, childCommand);
            info.Children.Add(child);
        }

        return info;
    }
}
