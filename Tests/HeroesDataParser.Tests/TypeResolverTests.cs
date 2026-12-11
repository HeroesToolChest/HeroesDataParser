using Spectre.Console.Cli;

namespace HeroesDataParser.Tests;

[TestClass]
public class TypeResolverTests
{
    [TestMethod]
    public void Dispose_ResolvedSingleton_SingletonIsDisposed()
    {
        // arrange
        ServiceCollection services = new();
        services.AddSingleton<DisposableService>();

        TypeResolver typeResolver = (TypeResolver)new TypeRegistrar(services).Build();
        DisposableService service = (DisposableService)typeResolver.Resolve(typeof(DisposableService))!;

        // act
        typeResolver.Dispose();

        // assert
        service.IsDisposed.Should().BeTrue();
    }

    [TestMethod]
    public void Run_CommandUsesSingleton_SingletonIsDisposedAfterTheCommandRuns()
    {
        // arrange
        ServiceCollection services = new();
        services.AddSingleton<DisposableService>();

        CommandAppTester app = new(new TypeRegistrar(services));
        app.SetDefaultCommand<DisposableServiceCommand>();

        // act
        CommandAppResult result = app.Run([]);

        // assert
        result.ExitCode.Should().Be(0);
        DisposableServiceCommand.LastService.Should().NotBeNull();
        DisposableServiceCommand.LastService!.IsDisposedWhileRunning.Should().BeFalse();
        DisposableServiceCommand.LastService.IsDisposed.Should().BeTrue();
    }

    private sealed class DisposableService : IDisposable
    {
        public bool IsDisposed { get; private set; }

        public bool IsDisposedWhileRunning { get; set; }

        public void Dispose() => IsDisposed = true;
    }

    private sealed class DisposableServiceCommand(DisposableService service) : Command<EmptyCommandSettings>
    {
        // only set by Run_CommandUsesSingleton_SingletonIsDisposedAfterTheCommandRuns
        public static DisposableService? LastService { get; private set; }

        public override int Execute(CommandContext context, EmptyCommandSettings settings, CancellationToken cancellationToken)
        {
            service.IsDisposedWhileRunning = service.IsDisposed;
            LastService = service;

            return 0;
        }
    }
}
