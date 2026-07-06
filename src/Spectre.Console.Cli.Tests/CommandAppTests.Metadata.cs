namespace Spectre.Console.Tests.Unit.Cli;

public sealed partial class CommandAppTests
{
    public sealed class Metadata_Commands
    {
        private sealed class MetadataSettings : CommandSettings
        {
            public int Count { get; set; }
            public bool Verbose { get; set; }
            public string[] Names { get; set; } = Array.Empty<string>();
        }

        private class MetadataBranchSettings : CommandSettings
        {
        }

        private sealed class MetadataBranchCommandSettings : MetadataBranchSettings
        {
            public int Count { get; set; }
        }

        private sealed class MetadataFactorySettings : CommandSettings
        {
            public int Seed { get; }
            public int Count { get; set; }

            public MetadataFactorySettings(int seed)
            {
                Seed = seed;
            }
        }

        private sealed class MetadataPairSettings : CommandSettings
        {
            public IDictionary<string, int>? Lookup { get; set; }
        }

        [Fact]
        public void Should_Execute_Metadata_Command_At_Root_Level()
        {
            // Given
            MetadataSettings? captured = null;
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.AddMetadataCommand(
                    new CommandMetadata<MetadataSettings>(
                        "meta",
                        (_, settings, _) =>
                        {
                            captured = settings;
                            return Task.FromResult(123);
                        })
                    .AddArgument<int>("count", 0, "<COUNT>", (settings, value) => settings.Count = value)
                    .AddOption<bool>("verbose", "-v|--verbose", (settings, value) => settings.Verbose = value)
                    .AddOption<string[]>("names", "--name <NAME>", (settings, value) => settings.Names = value ?? Array.Empty<string>()));
            });

            // When
            var result = app.Run(["meta", "42", "--verbose", "--name", "Alice", "--name", "Bob"]);

            // Then
            result.ShouldBe(123);
            captured.ShouldNotBeNull();
            captured.Count.ShouldBe(42);
            captured.Verbose.ShouldBeTrue();
            captured.Names.ShouldBe(["Alice", "Bob"]);
        }

        [Fact]
        public void Should_Execute_Metadata_Command_In_Branch()
        {
            // Given
            MetadataBranchCommandSettings? captured = null;
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.AddBranch<MetadataBranchSettings>("root", branch =>
                {
                    branch.AddMetadataCommand(
                        new CommandMetadata<MetadataBranchCommandSettings>(
                            "meta",
                            (_, settings, _) =>
                            {
                                captured = settings;
                                return Task.FromResult(7);
                            })
                        .AddArgument<int>("count", 0, "<COUNT>", (settings, value) => settings.Count = value));
                });
            });

            // When
            var result = app.Run(["root", "meta", "9"]);

            // Then
            result.ShouldBe(7);
            captured.ShouldNotBeNull();
            captured.Count.ShouldBe(9);
        }

        [Fact]
        public void Should_Execute_Metadata_Command_With_Custom_Settings_Factory()
        {
            // Given
            MetadataFactorySettings? captured = null;
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.AddMetadataCommand(
                    new CommandMetadata<MetadataFactorySettings>(
                        "factory",
                        (_, settings, _) =>
                        {
                            captured = settings;
                            return Task.FromResult(5);
                        })
                    .WithSettingsFactory(_ => new MetadataFactorySettings(73))
                    .AddArgument<int>("count", 0, "<COUNT>", (settings, value) => settings.Count = value));
            });

            // When
            var result = app.Run(["factory", "6"]);

            // Then
            result.ShouldBe(5);
            captured.ShouldNotBeNull();
            captured.Seed.ShouldBe(73);
            captured.Count.ShouldBe(6);
        }

        [Fact]
        public void Should_Use_Metadata_Custom_Converter()
        {
            // Given
            MetadataSettings? captured = null;
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.AddMetadataCommand(
                    new CommandMetadata<MetadataSettings>(
                        "convert",
                        (_, settings, _) =>
                        {
                            captured = settings;
                            return Task.FromResult(0);
                        })
                    .AddOption<int>(
                        "count",
                        "--count <COUNT>",
                        (settings, value) => settings.Count = value,
                        converter: value => Convert.ToInt32(((value as string) ?? string.Empty).Replace("0x", string.Empty), 16)));
            });

            // When
            var result = app.Run(["convert", "--count", "0x10"]);

            // Then
            result.ShouldBe(0);
            captured.ShouldNotBeNull();
            captured.Count.ShouldBe(16);
        }

        [Fact]
        public void Should_Use_Metadata_Custom_Validator()
        {
            // Given
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.AddMetadataCommand(
                    new CommandMetadata<MetadataSettings>(
                        "validate",
                        (_, _, _) => Task.FromResult(0))
                    .AddArgument<int>(
                        "count",
                        0,
                        "<COUNT>",
                        (settings, value) => settings.Count = value,
                        validators: context =>
                            (context.Value is int intValue && intValue >= 0)
                                ? ValidationResult.Success()
                                : ValidationResult.Error("Count must be non-negative.")));
            });

            // When
            var exception = Should.Throw<CommandRuntimeException>(() => app.Run(["validate", "-1"]));

            // Then
            exception.Message.ShouldContain("Count must be non-negative.");
        }

        [Fact]
        public void Should_Use_Metadata_Custom_Value_Provider()
        {
            // Given
            MetadataSettings? captured = null;
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.AddMetadataCommand(
                    new CommandMetadata<MetadataSettings>(
                        "provider",
                        (_, settings, _) =>
                        {
                            captured = settings;
                            return Task.FromResult(0);
                        })
                    .AddOption<int>(
                        "count",
                        "--count <COUNT>",
                        (settings, value) => settings.Count = value,
                        valueProvider: _ => (true, 99)));
            });

            // When
            var result = app.Run(["provider"]);

            // Then
            result.ShouldBe(0);
            captured.ShouldNotBeNull();
            captured.Count.ShouldBe(99);
        }

        [Fact]
        public void Should_Use_Metadata_Custom_Pair_Deconstructor()
        {
            // Given
            MetadataPairSettings? captured = null;
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.AddMetadataCommand(
                    new CommandMetadata<MetadataPairSettings>(
                        "pairs",
                        (_, settings, _) =>
                        {
                            captured = settings;
                            return Task.FromResult(0);
                        })
                    .AddOption<IDictionary<string, int>>(
                        "lookup",
                        "--map <PAIR>",
                        (settings, value) => settings.Lookup = value,
                        pairDeconstructor: (_, _, _, value) =>
                        {
                            var parts = (value ?? string.Empty).Split(':', StringSplitOptions.RemoveEmptyEntries);
                            return parts.Length == 2
                                ? (parts[0], Convert.ToInt32(parts[1]))
                                : (null, null);
                        }));
            });

            // When
            var result = app.Run(["pairs", "--map", "foo:3", "--map", "bar:4"]);

            // Then
            result.ShouldBe(0);
            captured.ShouldNotBeNull();
            captured.Lookup.ShouldNotBeNull();
            captured.Lookup["foo"].ShouldBe(3);
            captured.Lookup["bar"].ShouldBe(4);
        }

        [Fact]
        public void Should_Execute_Default_Metadata_Command()
        {
            // Given
            MetadataSettings? captured = null;
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.SetDefaultMetadataCommand(
                    new CommandMetadata<MetadataSettings>(
                        "ignored",
                        (_, settings, _) =>
                        {
                            captured = settings;
                            return Task.FromResult(11);
                        })
                    .AddOption<int>("count", "--count <COUNT>", (settings, value) => settings.Count = value));
            });

            // When
            var result = app.Run(["--count", "77"]);

            // Then
            result.ShouldBe(11);
            captured.ShouldNotBeNull();
            captured.Count.ShouldBe(77);
        }

        [Fact]
        public void Should_Execute_Metadata_Command_With_Aot_Command_App()
        {
            // Given
            MetadataSettings? captured = null;
            var app = new AotCommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.AddMetadataCommand(
                    new CommandMetadata<MetadataSettings>(
                        "meta",
                        (_, settings, _) =>
                        {
                            captured = settings;
                            return Task.FromResult(12);
                        })
                    .WithSettingsFactory(_ => new MetadataSettings())
                    .AddArgument<int>("count", 0, "<COUNT>", (settings, value) => settings.Count = value));
            });

            // When
            var result = app.Run(["meta", "3"]);

            // Then
            result.ShouldBe(12);
            captured.ShouldNotBeNull();
            captured.Count.ShouldBe(3);
        }

        [Fact]
        public void Should_Throw_In_Aot_Mode_When_Using_Reflective_Command_Registration()
        {
            // Given
            var app = new CommandApp();
            app.Configure(config =>
            {
                config.PropagateExceptions();
                config.UseAotMode();
                config.AddCommand<DogCommand>("dog");
            });

            // When
            var exception = Should.Throw<CommandConfigurationException>(() => app.Run(["dog", "4", "2"]));

            // Then
            exception.Message.ShouldContain("AOT mode requires metadata commands");
        }
    }
}
