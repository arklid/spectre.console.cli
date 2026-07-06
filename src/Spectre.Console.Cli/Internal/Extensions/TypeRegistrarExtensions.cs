namespace Spectre.Console.Cli;

internal static class TypeRegistrarExtensions
{
    public static void RegisterDependencies(this ITypeRegistrar registrar, CommandModel model, bool aotMode = false)
    {
        var stack = new Stack<CommandInfo>();
        model.Commands.ForEach(c => stack.Push(c));

        while (stack.Count > 0)
        {
            var command = stack.Pop();

            if (command.SettingsType == null)
            {
                // TODO: Error message
                throw new InvalidOperationException("Command setting type cannot be null.");
            }

            if (command.SettingsFactory == null && command.SettingsType is { IsAbstract: false, IsClass: true })
            {
                // Register the settings type
                if (!aotMode)
                {
                    registrar?.Register(command.SettingsType, command.SettingsType);
                }
            }

            if (command.CommandType != null)
            {
                if (!aotMode)
                {
                    registrar?.Register(command.CommandType, command.CommandType);
                }
            }

            foreach (var parameter in command.Parameters)
            {
                var pairDeconstructor = parameter.PairDeconstructor?.Type;
                if (pairDeconstructor != null)
                {
                    if (!aotMode)
                    {
                        registrar?.Register(pairDeconstructor, pairDeconstructor);
                    }
                }

                var typeConverterTypeName = parameter.Converter?.ConverterTypeName;
                if (!string.IsNullOrWhiteSpace(typeConverterTypeName))
                {
                    var typeConverterType = Type.GetType(typeConverterTypeName);
                    if (typeConverterType == null)
                    {
                        throw new InvalidOperationException($"Could not create type '{typeConverterTypeName}'");
                    }

                    if (!aotMode)
                    {
                        registrar?.Register(typeConverterType, typeConverterType);
                    }
                }
            }

            foreach (var child in command.Children)
            {
                stack.Push(child);
            }
        }
    }
}
