namespace Spectre.Console.Cli;

internal sealed class AotTypeResolverAdapter : ITypeResolver, IDisposable
{
    private readonly ITypeResolver? _resolver;

    public AotTypeResolverAdapter(ITypeResolver? resolver)
    {
        _resolver = resolver;
    }

    public object? Resolve(Type? type)
    {
        if (type == null)
        {
            throw new CommandRuntimeException("Cannot resolve null type.");
        }

        try
        {
            return _resolver?.Resolve(type);
        }
        catch (CommandAppException)
        {
            throw;
        }
        catch (Exception ex)
        {
            throw CommandRuntimeException.CouldNotResolveType(type, ex);
        }
    }

    public void Dispose()
    {
        if (_resolver is IDisposable disposable)
        {
            disposable.Dispose();
        }
    }
}
