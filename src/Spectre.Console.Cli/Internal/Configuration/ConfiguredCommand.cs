namespace Spectre.Console.Cli;

internal sealed class ConfiguredCommand
{
    public string Name { get; }
    public HashSet<string> Aliases { get; }
    public string? Description { get; set; }
    public object? Data { get; set; }
    public Type? CommandType { get; }
    public Type SettingsType { get; }
    public Func<CommandContext, CommandSettings, CancellationToken, Task<int>>? Delegate { get; }
    public Func<ITypeResolver, CommandSettings>? SettingsFactory { get; }
    public bool IsDefaultCommand { get; }
    public bool IsHidden { get; set; }
    public IList<CommandParameter> Parameters { get; }

    public IList<ConfiguredCommand> Children { get; }
    public IList<string[]> Examples { get; }

    private ConfiguredCommand(
        string name,
        Type? commandType,
        Type settingsType,
        Func<CommandContext, CommandSettings, CancellationToken, Task<int>>? @delegate,
        Func<ITypeResolver, CommandSettings>? settingsFactory,
        IEnumerable<CommandParameter>? parameters,
        bool isDefaultCommand)
    {
        Name = name;
        Aliases = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        CommandType = commandType;
        SettingsType = settingsType;
        Delegate = @delegate;
        SettingsFactory = settingsFactory;
        IsDefaultCommand = isDefaultCommand;

        // Default commands are always created as hidden.
        IsHidden = IsDefaultCommand;

        Children = new List<ConfiguredCommand>();
        Examples = new List<string[]>();
        Parameters = parameters != null ? new List<CommandParameter>(parameters) : new List<CommandParameter>();
    }

    public static ConfiguredCommand FromBranch(Type settings, string name)
    {
        return new ConfiguredCommand(name, null, settings, null, null, null, false);
    }

    public static ConfiguredCommand FromBranch<TSettings>(string name)
        where TSettings : CommandSettings
    {
        return new ConfiguredCommand(name, null, typeof(TSettings), null, null, null, false);
    }

    public static ConfiguredCommand FromType<TCommand>(string name, bool isDefaultCommand = false)
        where TCommand : class, ICommand
    {
        var settingsType = ConfigurationHelper.GetSettingsType(typeof(TCommand));
        if (settingsType == null)
        {
            throw CommandRuntimeException.CouldNotGetSettingsType(typeof(TCommand));
        }

        return new ConfiguredCommand(name, typeof(TCommand), settingsType, null, null, null, isDefaultCommand);
    }

    public static ConfiguredCommand FromDelegate<TSettings>(
        string name, Func<CommandContext, CommandSettings, CancellationToken, Task<int>>? @delegate = null)
        where TSettings : CommandSettings
    {
        return new ConfiguredCommand(name, null, typeof(TSettings), @delegate, null, null, false);
    }

    public static ConfiguredCommand FromMetadata<TSettings>(CommandMetadata<TSettings> metadata)
        where TSettings : CommandSettings
    {
        return FromMetadata(metadata, metadata.Name, isDefaultCommand: false);
    }

    public static ConfiguredCommand FromMetadata<TSettings>(
        CommandMetadata<TSettings> metadata,
        string name,
        bool isDefaultCommand)
        where TSettings : CommandSettings
    {
        var command = new ConfiguredCommand(
            name,
            commandType: null,
            settingsType: typeof(TSettings),
            @delegate: metadata.ExecuteAsync,
            settingsFactory: metadata.SettingsFactory,
            parameters: metadata.Parameters,
            isDefaultCommand: isDefaultCommand);

        if (isDefaultCommand)
        {
            command.IsHidden = true;
        }

        return command;
    }
}
