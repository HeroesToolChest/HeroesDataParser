namespace HeroesDataParser.Cli.Commands.CDNCacheCommands.Tests;

[TestClass]
public class CDNCacheDeleteCommandTests
{
    private readonly ILogger<CDNCacheDeleteCommand> _logger;
    private readonly ICDNCacheDeleteService _cdnCacheDeleteService;

    public CDNCacheDeleteCommandTests()
    {
        _logger = Substitute.For<ILogger<CDNCacheDeleteCommand>>();
        _cdnCacheDeleteService = Substitute.For<ICDNCacheDeleteService>();
    }

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(true, 0)]
    [DataRow(false, 1)]
    public async Task CDNCacheDeleteCommand_ServiceResult_ReturnsExitCode(bool serviceResult, int exitCode)
    {
        // arrange
        _cdnCacheDeleteService.Delete().Returns(serviceResult);

        ServiceCollection services = new();
        services.AddSingleton(_logger);
        services.AddSingleton(_cdnCacheDeleteService);

        CommandAppTester app = new(new TypeRegistrar(services));
        app.SetDefaultCommand<CDNCacheDeleteCommand>();

        // act
        CommandAppResult result = await app.RunAsync([], TestContext.CancellationToken);

        // assert
        result.ExitCode.Should().Be(exitCode);
        _cdnCacheDeleteService.Received(1).Delete();
    }
}
