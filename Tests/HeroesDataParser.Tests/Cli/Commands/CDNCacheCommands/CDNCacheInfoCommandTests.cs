namespace HeroesDataParser.Cli.Commands.CDNCacheCommands.Tests;

[TestClass]
public class CDNCacheInfoCommandTests
{
    private readonly ILogger<CDNCacheInfoCommand> _logger;
    private readonly ICDNCacheInfoService _cdnCacheInfoService;

    public CDNCacheInfoCommandTests()
    {
        _logger = Substitute.For<ILogger<CDNCacheInfoCommand>>();
        _cdnCacheInfoService = Substitute.For<ICDNCacheInfoService>();
    }

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(true, 0)]
    [DataRow(false, 1)]
    public async Task CDNCacheInfoCommand_ServiceResult_ReturnsExitCode(bool serviceResult, int exitCode)
    {
        // arrange
        _cdnCacheInfoService.DisplayInfo().Returns(serviceResult);

        ServiceCollection services = new();
        services.AddSingleton(_logger);
        services.AddSingleton(_cdnCacheInfoService);

        CommandAppTester app = new(new TypeRegistrar(services));
        app.SetDefaultCommand<CDNCacheInfoCommand>();

        // act
        CommandAppResult result = await app.RunAsync([], TestContext.CancellationToken);

        // assert
        result.ExitCode.Should().Be(exitCode);
        _cdnCacheInfoService.Received(1).DisplayInfo();
    }
}
