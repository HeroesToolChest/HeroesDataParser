using System.Globalization;

namespace HeroesDataParser.Cli.Commands.Tests;

[TestClass]
public class CASCExtractCommandTests
{
    private readonly ILogger<CASCExtractCommand> _logger;
    private readonly IOptions<CASCExtractOptions> _options;
    private readonly IOptions<HttpClientOptions> _httpClientOptions;
    private readonly IOptions<CDNCacheOptions> _cdnCacheOptions;
    private readonly ICASCExtractService _cascExtractorService;

    public CASCExtractCommandTests()
    {
        _logger = Substitute.For<ILogger<CASCExtractCommand>>();
        _options = Substitute.For<IOptions<CASCExtractOptions>>();
        _httpClientOptions = Substitute.For<IOptions<HttpClientOptions>>();
        _cdnCacheOptions = Substitute.For<IOptions<CDNCacheOptions>>();
        _cascExtractorService = Substitute.For<ICASCExtractService>();

        _cascExtractorService.RootDirectoryExtract(Arg.Any<CancellationToken>()).Returns(Task.FromResult(true));
    }

    public TestContext TestContext { get; set; }

    [TestMethod]
    public void CASCExtractCommand_GameStoragePathWithoutBuildInfoFile_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestXmlFiles",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("no '.build.info' file");
    }

    [TestMethod]
    public void CASCExtractCommand_InvalidStorageTypeRequiredArgument_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "mods",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("'mods' is not supported");
    }

    [TestMethod]
    public void CASCExtractCommand_MissingRequiredArgument_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "--storage-path", "aaa",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("Missing required argument 'storage-type'");
    }

    [TestMethod]
    public void CASCExtractCommand_MissingStoragePathOption_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("required when storage-type is 'game'");
    }

    [TestMethod]
    public void CASCExtractCommand_InvalidStoragePathOptionForOnline_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "online",
            "--storage-path", "TestGameDirectory",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("must not be specified when storage-type is 'online'");
    }

    [TestMethod]
    public void CASCExtractCommand_StoragePathDoesNotExists_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "-s", "aaa",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("does not exist");
    }

    [TestMethod]
    public void CASCExtractCommand_InvalidOptionForStorageType_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--download-ptr",
            "-s", "TestGameDirectory",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("--download-ptr is only valid when storage-type is 'online'");
    }

    [TestMethod]
    [DataRow("--concurrency", 0)]
    [DataRow("--concurrency", -2)]
    [DataRow("-c", 0)]
    public void CASCExtractCommand_InvalidConcurrency_ReturnsError(string option, int num)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "online",
            "-d", "mods",
            option, $"{num}",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("--concurrency must be -1 or a positive");
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(-2)]
    public void CASCExtractCommand_InvalidHttpTimeout_ReturnsError(int num)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--http-timeout", $"{num}",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("--http-timeout must be 0 or a positive integer");
    }

    [TestMethod]
    public void CASCExtractCommand_OutputDirectoryIsAnExistingFile_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "-s", "TestGameDirectory",
            "-d", "mods",
            "-o", Path.Combine("TestJsonFiles", "announcerpackdata_96477_enus.json"),
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("is an existing file and not a directory");
    }

    [TestMethod]
    public void CASCExtractCommand_DuplicatesWithoutFlatten_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "online",
            "--duplicates", "append",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("only valid when --flatten is specified");
    }

    [TestMethod]
    public async Task CASCExtractCommand_GameStorage_ExecutesSuccessfully()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "-s", "TestGameDirectory",
            "-d", "mods",
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.StorageLoad.Type.Should().Be(StorageType.Game);
        cascExtractOptions.StorageLoad.Path.Should().Be(Path.GetFullPath("TestGameDirectory"));
        cascExtractOptions.StorageLoad.Ptr.Should().BeFalse();
        cascExtractOptions.StorageLoad.DownloadMissing.Should().BeTrue();
        cascExtractOptions.IncludeFilters.Should().ContainSingle().And.Contain(CASCExtractSettings.AllIncludePattern);
        cascExtractOptions.ExcludeFilters.Should().BeEmpty();
        cascExtractOptions.Concurrency.Should().Be(-1);
        cascExtractOptions.OutputDirectory.Should().Be(Path.GetFullPath("TestXmlFiles"));
    }

    [TestMethod]
    public async Task CASCExtractCommand_NoDownloadMissingOption_DisablesDownloadMissing()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);
        _httpClientOptions.Value.Returns(new HttpClientOptions());

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "-s", "TestGameDirectory",
            "--no-download-missing",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.StorageLoad.DownloadMissing.Should().BeFalse();
        result.Context!.Remaining.Parsed.Should().BeEmpty();
    }

    [TestMethod]
    public void CASCExtractCommand_NoDownloadMissingOptionForOnlineStorage_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "online",
            "--no-download-missing",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("--no-download-missing is only valid when storage-type is 'game'");
    }

    [TestMethod]
    public async Task CASCExtractCommand_OnlineWithPtr_ExecutesSuccessfully()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "--download-ptr",
            "-d", "mods",
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.StorageLoad.Type.Should().Be(StorageType.Online);
        cascExtractOptions.StorageLoad.Path.Should().BeNull();
        cascExtractOptions.StorageLoad.Ptr.Should().BeTrue();
        cascExtractOptions.StorageLoad.DownloadMissing.Should().BeFalse();
        cascExtractOptions.IncludeFilters.Should().ContainSingle().And.Contain(CASCExtractSettings.AllIncludePattern);
        cascExtractOptions.Concurrency.Should().Be(-1);
        cascExtractOptions.OutputDirectory.Should().Be(Path.GetFullPath("TestXmlFiles"));
    }

    [TestMethod]
    public async Task CASCExtractCommand_HdpFilter_ExecutesSuccessfully()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "-d", "mods",
            "-i", ":hdp:",
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.IncludeFilters.Should().BeEquivalentTo(
        [
            "**/gamestrings.txt",
            "**/buildid.txt",
            "**/assets.txt",
            "**/*.xml",
            "**/*.s2mv",
            "**/*.s2ma",
            "**/*.stormstyle",
            "**/*.stormlayout",
            "**/documentinfo",
        ]);
        cascExtractOptions.ExcludeFilters.Should().BeEmpty();
    }

    [TestMethod]
    public async Task CASCExtractCommand_HdpFilterWithAdditionalFilters_ExecutesSuccessfully()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "-d", "mods",
            "-i", ":hdp:",
            "-i", "**/*.dds",
            "-i", "**/*.xml",
            "-e", "**/buildid.txt",
            "-e", "some.txt",
            "-e", "some.txt",
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.IncludeFilters.Should().BeEquivalentTo(
        [
            "**/gamestrings.txt",
            "**/buildid.txt",
            "**/assets.txt",
            "**/*.xml",
            "**/*.s2mv",
            "**/*.s2ma",
            "**/*.stormstyle",
            "**/*.stormlayout",
            "**/documentinfo",
            "**/*.dds",
        ]);
        cascExtractOptions.ExcludeFilters.Should().BeEquivalentTo(["**/buildid.txt", "some.txt"]);
    }

    [TestMethod]
    public async Task CASCExtractCommand_CustomIncludeFilter_ExecutesSuccessfully()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "-d", "mods",
            "-i", "xml",
            "-i", ".txt",
            "-i", ".txt",
            "-i", "folder/**/*",
            "-i", "folder\\folder\\**\\file.txt",
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.IncludeFilters.Should().BeEquivalentTo(["xml", ".txt", "folder/**/*", "folder/folder/**/file.txt"]);
    }

    [TestMethod]
    [DataRow("--concurrency", 4)]
    [DataRow("-c", 4)]
    [DataRow("--concurrency", -1)]
    public async Task CASCExtractCommand_CustomConcurrency_ExecutesSuccessfully(string option, int concurrency)
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "-d", "mods",
            option, $"{concurrency}",
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.Concurrency.Should().Be(concurrency);
    }

    [TestMethod]
    [DataRow("--threads")]
    [DataRow("-t")]
    public void CASCExtractCommand_RemovedThreadsOption_IsUnknownOption(string option)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();
        app.Configure(config => config.Settings.StrictParsing = true);

        // act
        CommandAppResult result = app.Run(
        [
            "online",
            option, "4",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("Unknown option");
    }

    [TestMethod]
    [DataRow(29)]
    [DataRow(0)]
    public async Task CASCExtractCommand_HttpTimeoutOption_ExecutesSuccessfully(int httpTimeout)
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new()
        {
            TimeoutSeconds = httpTimeout,
        };
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--http-timeout", $"{httpTimeout}",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        httpClientOptions.TimeoutSeconds.Should().Be(httpTimeout);
    }

    [TestMethod]
    public async Task CASCExtractCommand_NoHttpTimeoutOption_ExecutesSuccessfully()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        httpClientOptions.TimeoutSeconds.Should().Be(Constants.HttpClientTimeoutSeconds);
    }

    [TestMethod]
    public async Task CASCExtractCommand_NoOutputDirectory_DefaultsToCurrentDirectory()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "-d", "mods",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.OutputDirectory.Should().Be(".");
    }

    [TestMethod]
    [DataRow("error", ExtractDuplicateHandling.Error)]
    [DataRow("ignore", ExtractDuplicateHandling.Ignore)]
    [DataRow("Overwrite", ExtractDuplicateHandling.Overwrite)]
    [DataRow("APPEND", ExtractDuplicateHandling.Append)]
    public async Task CASCExtractCommand_FlattenWithDuplicates_ExecutesSuccessfully(string value, ExtractDuplicateHandling expected)
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "--flatten",
            "--duplicates", value,
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.Flatten.Should().BeTrue();
        cascExtractOptions.DuplicateHandling.Should().Be(expected);
    }

    [TestMethod]
    public async Task CASCExtractCommand_FlattenWithoutDuplicates_DefaultsToError()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "--flatten",
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cascExtractOptions.DuplicateHandling.Should().Be(ExtractDuplicateHandling.Error);
    }

    [TestMethod]
    public async Task CASCExtractCommand_ServiceReturnsFalse_ReturnsExitCode1()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        _cascExtractorService.RootDirectoryExtract(Arg.Any<CancellationToken>()).Returns(Task.FromResult(false));

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "-d", "mods",
            "-o", "TestXmlFiles",
        ],
        TestContext.CancellationToken);

        // assert
        result.ExitCode.Should().Be(1);
        await _cascExtractorService.Received(1).RootDirectoryExtract(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    [DataRow("--no-cdn-cache")]
    [DataRow("--cdn-cache-max-size", "100")]
    [DataRow("--cdn-cache-max-unused-days", "10")]
    public void CASCExtractCommand_CDNCacheOptionWithNoDownloadMissing_ReturnsError(string option, string? value = null)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game", "--storage-path", "TestGameDirectory",
            "--no-download-missing",
            option,
            .. value is null ? Array.Empty<string>() : [value],
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain($"{option} cannot be used with --no-download-missing");
    }

    [TestMethod]
    [DataRow("--cdn-cache-max-size")]
    [DataRow("--cdn-cache-max-unused-days")]
    public void CASCExtractCommand_NegativeCDNCacheLimit_ReturnsError(string option)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "online",
            option, "-1",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain($"{option} must be 0 or a positive integer");
    }

    [TestMethod]
    [DataRow("--cdn-cache-max-size")]
    [DataRow("--cdn-cache-max-unused-days")]
    public void CASCExtractCommand_CDNCacheLimitWithNoCDNCache_ReturnsError(string option)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "online",
            "--no-cdn-cache",
            option, "100",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain($"{option} cannot be used with --no-cdn-cache");
    }

    [TestMethod]
    [DataRow("online")]
    [DataRow("game", "-s", "TestGameDirectory")]
    public async Task CASCExtractCommand_NoCDNCacheOption_DisablesCDNCache(params string[] storageArguments)
    {
        // arrange
        CDNCacheOptions cdnCacheOptions = new();
        _cdnCacheOptions.Value.Returns(cdnCacheOptions);
        _options.Value.Returns(new CASCExtractOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            .. storageArguments,
            "--no-cdn-cache",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cdnCacheOptions.Enabled.Should().BeFalse();
    }

    [TestMethod]
    [DataRow(0, 0, "online")]
    [DataRow(512, 7, "online")]
    [DataRow(512, 7, "game", "-s", "TestGameDirectory")]
    public async Task CASCExtractCommand_CDNCacheLimitOptions_SetsCDNCacheLimits(int maxSizeMB, int maxUnusedDays, params string[] storageArguments)
    {
        // arrange
        CDNCacheOptions cdnCacheOptions = new();
        _cdnCacheOptions.Value.Returns(cdnCacheOptions);
        _options.Value.Returns(new CASCExtractOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            .. storageArguments,
            "--cdn-cache-max-size", maxSizeMB.ToString(CultureInfo.InvariantCulture),
            "--cdn-cache-max-unused-days", maxUnusedDays.ToString(CultureInfo.InvariantCulture),
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cdnCacheOptions.Enabled.Should().BeTrue();
        cdnCacheOptions.MaxSizeMB.Should().Be(maxSizeMB);
        cdnCacheOptions.MaxUnusedDays.Should().Be(maxUnusedDays);
    }

    [TestMethod]
    public async Task CASCExtractCommand_NoCDNCacheOptions_KeepsDefaults()
    {
        // arrange
        CDNCacheOptions cdnCacheOptions = new();
        _cdnCacheOptions.Value.Returns(cdnCacheOptions);
        _options.Value.Returns(new CASCExtractOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cdnCacheOptions.Enabled.Should().BeTrue();
        cdnCacheOptions.MaxSizeMB.Should().Be(1024);
        cdnCacheOptions.MaxUnusedDays.Should().Be(30);
    }

    [TestMethod]
    public async Task CASCExtractCommand_CancellationToken_IsPassedToService()
    {
        // arrange
        CASCExtractOptions cascExtractOptions = new();
        _options.Value.Returns(cascExtractOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        using CancellationTokenSource cancellationTokenSource = CancellationTokenSource.CreateLinkedTokenSource(TestContext.CancellationToken);

        // cancelled during the call, while the token the service got is still in use
        bool isServiceTokenCancelled = false;
        _cascExtractorService.RootDirectoryExtract(Arg.Any<CancellationToken>()).Returns(callInfo =>
        {
            CancellationToken serviceToken = callInfo.Arg<CancellationToken>();

            cancellationTokenSource.Cancel();
            isServiceTokenCancelled = serviceToken.IsCancellationRequested;

            return Task.FromResult(true);
        });

        TypeRegistrar registrar = new(GetServiceCollection());

        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<CASCExtractCommand>();

        // act
        await app.RunAsync(
        [
            "online",
        ],
        cancellationTokenSource.Token);

        // assert
        isServiceTokenCancelled.Should().BeTrue("the service gets the command's token, which is cancelled with the app's token");
    }

    private ServiceCollection GetServiceCollection()
    {
        ServiceCollection services = new();
        services.AddSingleton(_logger);
        services.AddSingleton(_options);
        services.AddSingleton(_httpClientOptions);
        services.AddSingleton(_cdnCacheOptions);
        services.AddSingleton(_cascExtractorService);

        return services;
    }

    private async Task AssertCommandSuccessful(CommandAppResult result)
    {
        result.ExitCode.Should().Be(0);
        await _cascExtractorService.Received(1).RootDirectoryExtract(Arg.Any<CancellationToken>());
    }
}