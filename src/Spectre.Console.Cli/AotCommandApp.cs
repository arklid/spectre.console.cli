using Spectre.Console.Cli.Internal.Configuration;

namespace Spectre.Console.Cli;

/// <summary>
/// The entry point for an AOT-focused command line application.
/// </summary>
public sealed class AotCommandApp : ICommandApp
{
    private readonly Configurator _configurator;
    private readonly AotCommandExecutor _executor;

    /// <summary>
    /// Initializes a new instance of the <see cref="AotCommandApp"/> class.
    /// </summary>
    /// <param name="registrar">The registrar.</param>
    public AotCommandApp(ITypeRegistrar? registrar = null)
    {
        registrar ??= new AotTypeRegistrar();

        _configurator = new Configurator(registrar);
        _configurator.Settings.AotMode = true;
        _executor = new AotCommandExecutor(registrar);
    }

    /// <inheritdoc/>
    public void Configure(Action<IConfigurator> configuration)
    {
        if (configuration == null)
        {
            throw new ArgumentNullException(nameof(configuration));
        }

        configuration(_configurator);
    }

    /// <inheritdoc/>
    public int Run(IEnumerable<string> args, CancellationToken cancellationToken = default)
    {
        return RunAsync(args, cancellationToken).GetAwaiter().GetResult();
    }

    /// <inheritdoc/>
    public async Task<int> RunAsync(IEnumerable<string> args, CancellationToken cancellationToken = default)
    {
        try
        {
            return await _executor
                .ExecuteAsync(_configurator, args, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception ex)
        {
            if (_configurator.Settings.PropagateExceptions)
            {
                throw;
            }

            if (_configurator.Settings.ExceptionHandler != null)
            {
                return _configurator.Settings.ExceptionHandler(ex, null);
            }

            if (ex is OperationCanceledException)
            {
                return _configurator.Settings.CancellationExitCode;
            }

            var console = _configurator.Settings.Console.GetConsole();
            if (console != null)
            {
                console.MarkupLine($"[red]Error:[/] {ex.Message.EscapeMarkup()}");
            }

            return -1;
        }
    }
}
