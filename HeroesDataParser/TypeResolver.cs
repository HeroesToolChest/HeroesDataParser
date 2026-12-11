namespace HeroesDataParser;

// for spectre.console dependency injection
// spectre.console disposes the resolver once the command has run, which disposes the provider and so its singletons,
// e.g. HeroesStormLoaderService, which disposes the CASC storage, which prunes the CDN cache
public sealed class TypeResolver(IServiceProvider provider) : ITypeResolver, IDisposable
{
    public object? Resolve(Type? type) => type is null ? null : provider.GetService(type);

    public void Dispose()
    {
        if (provider is IDisposable disposable)
            disposable.Dispose();
    }
}
