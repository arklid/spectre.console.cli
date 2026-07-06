using Spectre.Console;
using Spectre.Console.Cli;

var app = new AotCommandApp();

app.Configure(config =>
{
    config.SetApplicationName("aot-sample");
    config.SetDefaultMetadataCommand(
        new CommandMetadata<GreetSettings>(
            "greet",
            (_, settings, _) =>
            {
                var style = settings.Excited ? "[yellow]" : "[green]";
                AnsiConsole.MarkupLine($"{style}Hello, {settings.Name.EscapeMarkup()}![/]");
                return Task.FromResult(0);
            })
        .WithSettingsFactory(_ => new GreetSettings())
        .AddOption<string>(
            propertyName: nameof(GreetSettings.Name),
            template: "-n|--name <NAME>",
            setter: (settings, value) => settings.Name = value ?? "world",
            defaultValue: "world")
        .AddOption<bool>(
            propertyName: nameof(GreetSettings.Excited),
            template: "-e|--excited",
            setter: (settings, value) => settings.Excited = value));

    config.AddMetadataCommand(
        new CommandMetadata<SumSettings>(
            "sum",
            (_, settings, _) =>
            {
                var total = settings.Values.Sum();
                AnsiConsole.MarkupLine($"[blue]Total:[/] {total}");
                return Task.FromResult(0);
            })
        .WithSettingsFactory(_ => new SumSettings())
        .AddArgument<int[]>(
            propertyName: nameof(SumSettings.Values),
            position: 0,
            template: "<VALUES>",
            setter: (settings, value) => settings.Values = value ?? Array.Empty<int>(),
            validators: context =>
                context.Value is int[] values && values.Length > 0
                    ? ValidationResult.Success()
                    : ValidationResult.Error("Provide at least one number."))
        .AddOption<int>(
            propertyName: nameof(SumSettings.Offset),
            template: "-o|--offset <OFFSET>",
            setter: (settings, value) => settings.Offset = value,
            converter: value => Convert.ToInt32(value)));
});

return await app.RunAsync(args).ConfigureAwait(false);

public sealed class GreetSettings : CommandSettings
{
    public string Name { get; set; } = "world";

    public bool Excited { get; set; }
}

public sealed class SumSettings : CommandSettings
{
    public int[] Values { get; set; } = Array.Empty<int>();

    public int Offset { get; set; }
}
