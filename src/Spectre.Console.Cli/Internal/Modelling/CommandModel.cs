namespace Spectre.Console.Cli;

internal sealed class CommandModel : ICommandContainer, ICommandModel
{
    public string? ApplicationName { get; }
    public string? ApplicationVersion { get; }
    public ParsingMode ParsingMode { get; }
    public IList<CommandInfo> Commands { get; }
    public IList<string[]> Examples { get; }

    public CommandInfo? DefaultCommand => Commands.FirstOrDefault(c => c.IsDefaultCommand);

    string ICommandModel.ApplicationName => GetApplicationName(ApplicationName);
    IReadOnlyList<ICommandInfo> Help.ICommandContainer.Commands => Commands.Cast<ICommandInfo>().ToList();
    ICommandInfo? Help.ICommandContainer.DefaultCommand => DefaultCommand;
    IReadOnlyList<string[]> Help.ICommandContainer.Examples => (IReadOnlyList<string[]>)Examples;

    public CommandModel(
        CommandAppSettings settings,
        IEnumerable<CommandInfo> commands,
        IEnumerable<string[]> examples)
    {
        ApplicationName = settings.ApplicationName;
        ApplicationVersion = settings.ApplicationVersion;
        ParsingMode = settings.ParsingMode;
        Commands = new List<CommandInfo>(commands);
        Examples = new List<string[]>(examples);
    }

    /// <summary>
    /// Gets the name of the application.
    /// If the provided <paramref name="applicationName"/> is not null or empty,
    /// it is returned. Otherwise, the name of the current application
    /// is determined based on the executable file's name.
    /// </summary>
    /// <param name="applicationName">The optional name of the application.</param>
    /// <returns>
    /// The name of the application, or a default value of "?" if no valid application name can be determined.
    /// </returns>
    private static string GetApplicationName(string? applicationName)
    {
        return
            applicationName ??
            Path.GetFileName(GetApplicationFile()) ?? // null is propagated by GetFileName
            "?";
    }

    private static string? GetApplicationFile()
    {
#if NETSTANDARD2_0
        return Process.GetCurrentProcess().MainModule?.FileName;
#else
        return Environment.ProcessPath
            ?? Process.GetCurrentProcess().MainModule?.FileName
            ?? Environment.GetCommandLineArgs().FirstOrDefault();
#endif
    }
}
