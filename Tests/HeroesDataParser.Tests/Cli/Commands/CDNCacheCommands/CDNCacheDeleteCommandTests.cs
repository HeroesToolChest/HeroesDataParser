namespace HeroesDataParser.Cli.Commands.CDNCacheCommands.Tests;

[TestClass]
public class CDNCacheDeleteCommandTests
{
    private readonly ILogger<CDNCacheDeleteCommand> _logger;
    private readonly IOptions<CDNCacheDeleteOptions> _options;
    private readonly ICDNCacheDeleteService _cdnCacheDeleteService;
    private readonly CDNCacheDeleteOptions _cdnCacheDeleteOptions = new();

    public CDNCacheDeleteCommandTests()
    {
        _logger = Substitute.For<ILogger<CDNCacheDeleteCommand>>();
        _options = Substitute.For<IOptions<CDNCacheDeleteOptions>>();
        _cdnCacheDeleteService = Substitute.For<ICDNCacheDeleteService>();

        _options.Value.Returns(_cdnCacheDeleteOptions);
    }

    public TestContext TestContext { get; set; } = null!;

    [TestMethod]
    [DataRow(true, 0)]
    [DataRow(false, 1)]
    public async Task CDNCacheDeleteCommand_ServiceResult_ReturnsExitCode(bool serviceResult, int exitCode)
    {
        // arrange
        _cdnCacheDeleteService.Delete(Arg.Any<CancellationToken>()).Returns(serviceResult);

        // act
        CommandAppResult result = await RunCommand();

        // assert
        result.ExitCode.Should().Be(exitCode);
        await _cdnCacheDeleteService.Received(1).Delete(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true, "-y")]
    [DataRow(true, "--yes")]
    public async Task CDNCacheDeleteCommand_YesOption_SetsSkipConfirmation(bool expected, params string[] args)
    {
        // arrange
        _cdnCacheDeleteService.Delete(Arg.Any<CancellationToken>()).Returns(true);

        // act
        CommandAppResult result = await RunCommand(args);

        // assert
        result.ExitCode.Should().Be(0);
        _cdnCacheDeleteOptions.SkipConfirmation.Should().Be(expected);
    }

    private async Task<CommandAppResult> RunCommand(params string[] args)
    {
        ServiceCollection services = new();
        services.AddSingleton(_logger);
        services.AddSingleton(_options);
        services.AddSingleton(_cdnCacheDeleteService);

        CommandAppTester app = new(new TypeRegistrar(services));
        app.SetDefaultCommand<CDNCacheDeleteCommand>();

        return await app.RunAsync(args, TestContext.CancellationToken);
    }
}
