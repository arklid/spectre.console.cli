# Spectre.Console.Cli AOT Sample

This sample demonstrates the AOT-focused path using:

- `AotCommandApp`
- metadata command registration (`CommandMetadata<TSettings>`)
- explicit settings factories (`WithSettingsFactory(...)`)

## Run (JIT)

```powershell
dotnet run --project src/Spectre.Console.Cli.AotSample/Spectre.Console.Cli.AotSample.csproj -- --name Ada
dotnet run --project src/Spectre.Console.Cli.AotSample/Spectre.Console.Cli.AotSample.csproj -- sum 1 2 3 -o 5
```

## Publish Native AOT

```powershell
dotnet publish src/Spectre.Console.Cli.AotSample/Spectre.Console.Cli.AotSample.csproj `
  -f net10.0 -c Release -r win-x64 --self-contained true `
  -p:PublishAot=true -p:TargetFrameworks=net10.0
```

Output binary:

- `src/Spectre.Console.Cli.AotSample/bin/Release/net10.0/win-x64/publish/Spectre.Console.Cli.AotSample.exe`
