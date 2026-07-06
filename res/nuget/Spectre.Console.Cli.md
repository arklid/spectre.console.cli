# `Spectre.Console.Cli`

`Spectre.Console.Cli` is a modern library for parsing command line arguments. While it's extremely opinionated in what it does, it tries to follow established industry conventions, and draws its inspiration from applications you use everyday.

Detailed instructions for using this library is located on the project website, https://spectreconsole.net

## Explicit Metadata Commands

If you need an AOT-friendlier path, configure commands with explicit metadata instead of reflective settings discovery.

```csharp
var app = new AotCommandApp();
app.Configure(config =>
{
    config.AddMetadataCommand(
        new CommandMetadata<MySettings>("run", (context, settings, cancellationToken) =>
            Task.FromResult(0))
        .WithSettingsFactory(_ => new MySettings())
        .AddArgument<int>("count", 0, "<COUNT>", (settings, value) => settings.Count = value)
        .AddOption<bool>("verbose", "-v|--verbose", (settings, value) => settings.Verbose = value)
        .AddOption<int>(
            "seed",
            "--seed <SEED>",
            (settings, value) => settings.Seed = value,
            converter: value => Convert.ToInt32(value)));
});
```

`AddOption(...)` and `AddArgument(...)` also support `valueProvider` and `pairDeconstructor` delegates.

Use `SetDefaultMetadataCommand(...)` when you need a metadata-driven default command.

If you still use `CommandApp`, call `UseAotMode()` to enforce metadata-only command configuration at runtime.
