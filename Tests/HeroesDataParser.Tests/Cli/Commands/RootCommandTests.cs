using Spectre.Console;
using Spectre.Console.Cli;
using System.Globalization;

namespace HeroesDataParser.Cli.Commands.Tests;

[TestClass]
public sealed class RootCommandTests : IDisposable
{
    private readonly ILogger<RootCommand> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IOptions<HttpClientOptions> _httpClientOptions;
    private readonly IOptions<CDNCacheOptions> _cdnCacheOptions;
    private readonly IAnsiConsole _console;
    private readonly IPreLoaderService _preLoaderService;
    private readonly IMainService _mainService;
    private readonly IPostCleanupService _postCleanupService;
    private readonly IResultSummaryService _resultSummaryService;

    private readonly string _modsDirectory;

    public RootCommandTests()
    {
        _logger = Substitute.For<ILogger<RootCommand>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _httpClientOptions = Substitute.For<IOptions<HttpClientOptions>>();
        _cdnCacheOptions = Substitute.For<IOptions<CDNCacheOptions>>();
        _console = Substitute.For<IAnsiConsole>();
        _preLoaderService = Substitute.For<IPreLoaderService>();
        _mainService = Substitute.For<IMainService>();
        _postCleanupService = Substitute.For<IPostCleanupService>();
        _resultSummaryService = Substitute.For<IResultSummaryService>();

        // an extracted 'mods' directory, which has an info file
        _modsDirectory = Directory.CreateTempSubdirectory("hdp-root-command-tests").FullName;
        File.WriteAllText(Path.Join(_modsDirectory, HeroesLoader.ModsHdpInfoFileName), "{}");
    }

    public TestContext TestContext { get; set; }

    public void Dispose()
    {
        Directory.Delete(_modsDirectory, true);
    }

    [TestMethod]
    public void RootCommand_MissingRequiredArguments_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "--storage-path", "TestGameDirectory",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("Missing required argument 'storage-type'");
    }

    [TestMethod]
    [DataRow("game")]
    [DataRow("mods")]
    public void RootCommand_MissingStoragePathOption_ReturnsError(string storageType)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            $"{storageType}",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("--storage-path is required");
    }

    [TestMethod]
    public void RootCommand_OnlineWithStoragePath_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "online",
            "--storage-path", "TestGameDirectory",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("must not be specified");
    }

    [TestMethod]
    public void RootCommand_InvalidStoragePath_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "aaa",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("does not exist");
    }

    [TestMethod]
    [DataRow]
    [DataRow("--heroes-version")]
    [DataRow("--set-heroes-version", "1.2.3.4")]
    public void RootCommand_GameStoragePathWithoutBuildInfoFile_ReturnsError(params string[] options)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestXmlFiles",
            .. options,
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("no '.build.info' file");
    }

    [TestMethod]
    public void RootCommand_ModsStoragePathWithoutInfoFile_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "mods",
            "--storage-path", "TestXmlFiles",
            "--set-heroes-version", "1.2.3.4",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("no 'hdp.info' file");
        result.Output.Should().Contain("casc-extract");
    }

    [TestMethod]
    public void RootCommand_InvalidOutputPath_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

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
    [DataRow("game")]
    [DataRow("mods")]
    public void RootCommand_InvalidWithPtr_ReturnsError(string storageType)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            $"{storageType}",
            "--storage-path", "TestGameDirectory",
            "--download-ptr",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("--download-ptr is only valid when storage-type is 'online'");
    }

    [TestMethod]
    [DataRow("abc")]
    [DataRow("10")]
    [DataRow("4.5.3")]
    public void RootCommand_WithInvalidHeroesVersion_ReturnsError(string heroesVersion)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--set-heroes-version", $"{heroesVersion}",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("not in the correct format");
    }

    [TestMethod]
    public void RootCommand_WithInvalidExtractor_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--extractor", "hero",
            "--extractor", "aaa",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("invalid extractor");
    }

    [TestMethod]
    public void RootCommand_InvalidExtractorWithInvalidImageOption_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--extractor", "hero",
            "--extractor", "unit",
            "--extractor", "announcerpack:aa",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("invalid extractor option");
    }

    [TestMethod]
    [DataRow("hero,unit", "hero,unit")]
    [DataRow("hero,unit:i", "hero,unit")]
    [DataRow("1", "1")]
    [DataRow("99999999", "99999999")]
    [DataRow("-1", "-1")]
    public void RootCommand_ExtractorIsNotASingleName_ReturnsError(string extractor, string invalidExtractor)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            $"--extractor={extractor}",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain($"--extractor has an invalid extractor '{invalidExtractor}'");
    }

    [TestMethod]
    [DataRow("abillink:i")]
    [DataRow("AbilLink:images")]
    public void RootCommand_AbilLinkExtractorWithImageOption_ReturnsError(string extractor)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--extractor", extractor,
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("has no images");
    }

    [TestMethod]
    [DataRow("enus,dede")] // parses as an enum value that is only one of the locales
    [DataRow("dede,eses")] // parses as an enum value of another locale
    [DataRow("1")]
    [DataRow("99")]
    [DataRow("-1")]
    public void RootCommand_LocaleIsNotASingleName_ReturnsError(string locale)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            $"--localization={locale}",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain($"--localization has an invalid locale '{locale}'");
    }

    [TestMethod]
    public void RootCommand_InvalidLocale_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--localization", "enus",
            "--localization", "aaa",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("invalid locale");
    }

    [TestMethod]
    public void RootCommand_InvalidGameStringText_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--gamestring-text", "7",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("must be a value less");
    }

    [TestMethod]
    public void RootCommand_InvalidLocalizedText_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--localized-text", "3",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("must be a value less");
    }

    [TestMethod]
    public void RootCommand_InvalidMapJsonOutput_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--map-specific-json-output", "4",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("--map-specific-json-output must be a value less than 4");
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-2)]
    public void RootCommand_InvalidThreads_ReturnsError(int num)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--threads", $"{num}",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("must be -1 or a positive");
    }

    [TestMethod]
    [DataRow(-1)]
    [DataRow(-2)]
    public void RootCommand_InvalidHttpTimeout_ReturnsError(int num)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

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
    public void RootCommand_InvalidPreserveConstantVars_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--gs-preserve-constant-vars",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("cannot be used without");
    }

    [TestMethod]
    public void RootCommand_InvalidPreserveStyleVars_ReturnsError()
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--gs-preserve-style-vars",
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain("cannot be used without");
    }

    [TestMethod]
    [DataRow("game")]
    [DataRow("mods")]
    public async Task RootCommand_WithDefaultValidArguments_ExecutesSuccessfully(string storageType)
    {
        // arrange
        string storageDirectory = storageType == "game" ? Path.GetFullPath("TestGameDirectory") : _modsDirectory;

        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            $"{storageType}",
            "--storage-path", storageDirectory,
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.Extractors.Should().ContainKey(ExtractDataOptions.Hero);
        rootOptions.Extractors[ExtractDataOptions.Hero].IsEnabled.Should().BeTrue();
        rootOptions.Extractors[ExtractDataOptions.Hero].Images.Should().BeFalse();
        rootOptions.Localizations.Should().Contain(StormLocale.ENUS);
        rootOptions.StorageLoad.Ptr.Should().BeFalse();
        rootOptions.StorageLoad.Type.Should().Be(storageType == "game" ? StorageType.Game : StorageType.Mods);
        rootOptions.StorageLoad.Path.Should().Be(storageDirectory);
        rootOptions.OutputDirectory.Should().Be(".");
        rootOptions.GameStringText.Type.Should().Be(GameStringTextType.RawText);
        rootOptions.GameStringText.ReplaceFontStylesVars.Should().BeFalse();
        rootOptions.GameStringText.PreserveFontConstantVars.Should().BeFalse();
        rootOptions.GameStringText.PreserveFontStyleVars.Should().BeFalse();
        rootOptions.GameStringText.RemoveLevelExpressions.Should().BeFalse();
        rootOptions.LocalizedText.Should().Be(LocalizedTextOption.None);
        rootOptions.MapSpecificWriterJsonOutputType.Should().Be(MapSpecificWriterJsonOutputType.Patch);
        rootOptions.AllowEmptyMapSpecificPatchFiles.Should().BeFalse();
        rootOptions.AllowEmptyMapSpecificDirectories.Should().BeFalse();
        rootOptions.ShowLoadedCustomConfigFiles.Should().BeFalse();
        rootOptions.ShowMapDetails.Should().BeFalse();
        rootOptions.DisableMapSpecificJson.Should().BeFalse();
        rootOptions.JsonIndent.Should().BeTrue();
    }

    [TestMethod]
    public async Task RootCommand_WithOnlineOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "--download-ptr",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.Extractors.Should().ContainKey(ExtractDataOptions.Hero);
        rootOptions.Extractors[ExtractDataOptions.Hero].IsEnabled.Should().BeTrue();
        rootOptions.Extractors[ExtractDataOptions.Hero].Images.Should().BeFalse();
        rootOptions.StorageLoad.Ptr.Should().BeTrue();
        rootOptions.StorageLoad.Type.Should().Be(StorageType.Online);
        rootOptions.StorageLoad.Path.Should().BeNull();
        rootOptions.OutputDirectory.Should().Be(".");
    }

    [TestMethod]
    public async Task RootCommand_WithOutputOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "-o", "tests",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.Extractors.Should().ContainKey(ExtractDataOptions.Hero);
        rootOptions.Extractors[ExtractDataOptions.Hero].IsEnabled.Should().BeTrue();
        rootOptions.Extractors[ExtractDataOptions.Hero].Images.Should().BeFalse();
        rootOptions.StorageLoad.Ptr.Should().BeFalse();
        rootOptions.StorageLoad.Type.Should().Be(StorageType.Game);
        rootOptions.StorageLoad.Path.Should().EndWith("TestGameDirectory");
        rootOptions.OutputDirectory.Should().EndWith("tests");
    }

    [TestMethod]
    public async Task RootCommand_WithHeroesVersionOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--set-heroes-version", "1.2.3.4_ptr",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.Extractors.Should().ContainKey(ExtractDataOptions.Hero);
        rootOptions.Extractors[ExtractDataOptions.Hero].IsEnabled.Should().BeTrue();
        rootOptions.Extractors[ExtractDataOptions.Hero].Images.Should().BeFalse();
        rootOptions.StorageLoad.Ptr.Should().BeFalse();
        rootOptions.StorageLoad.Type.Should().Be(StorageType.Game);
        rootOptions.StorageLoad.Path.Should().EndWith("TestGameDirectory");
        rootOptions.HeroesVersion.Major.Should().Be(1);
        rootOptions.HeroesVersion.Minor.Should().Be(2);
        rootOptions.HeroesVersion.Revision.Should().Be(3);
        rootOptions.HeroesVersion.Build.Should().Be(4);
        rootOptions.HeroesVersion.IsPtr.Should().BeTrue();
    }

    [TestMethod]
    public async Task RootCommand_WithExtractorOptions_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "-e", "unit",
            "-e", "announcerpack:images",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.Extractors.Should().ContainKeys(ExtractDataOptions.Unit, ExtractDataOptions.AnnouncerPack);
        rootOptions.Extractors[ExtractDataOptions.Unit].IsEnabled.Should().BeTrue();
        rootOptions.Extractors[ExtractDataOptions.Unit].Images.Should().BeFalse();
        rootOptions.Extractors[ExtractDataOptions.AnnouncerPack].IsEnabled.Should().BeTrue();
        rootOptions.Extractors[ExtractDataOptions.AnnouncerPack].Images.Should().BeTrue();
    }

    [TestMethod]
    public async Task RootCommand_WithExtractorOptionAsAll_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "-e", "all:i",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        foreach (ExtractDataOptions option in Enum.GetValues<ExtractDataOptions>())
        {
            if (option == ExtractDataOptions.None || option == ExtractDataOptions.All)
                continue;

            rootOptions.Extractors[option].IsEnabled.Should().BeTrue();

            // abil links have no images
            if (option == ExtractDataOptions.AbilLink)
                rootOptions.Extractors[option].Images.Should().BeFalse();
            else
                rootOptions.Extractors[option].Images.Should().BeTrue();
        }
    }

    [TestMethod]
    public async Task RootCommand_WithLocalizationOptions_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "-l", "frfr",
            "-l", "dede",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.Localizations.Should().Contain(StormLocale.FRFR);
        rootOptions.Localizations.Should().Contain(StormLocale.DEDE);
    }

    [TestMethod]
    public async Task RootCommand_WithLocalizationAllOptions_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "-l", "dede",
            "-l", "all",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        foreach (StormLocale stormLocale in Enum.GetValues<StormLocale>())
        {
            rootOptions.Localizations.Should().Contain(stormLocale);
        }
    }

    [TestMethod]
    public async Task RootCommand_WithGameStringTextOptions_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "-g", "PlainTextWithScalingWithNewlines",
            "--gs-replace-constant-vars",
            "--gs-replace-style-vars",
            "--gs-preserve-constant-vars",
            "--gs-preserve-style-vars",
            "--gs-remove-level-expressions",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.GameStringText.Type.Should().Be(GameStringTextType.PlainTextWithScalingWithNewlines);
        rootOptions.GameStringText.ReplaceFontConstantVars.Should().BeTrue();
        rootOptions.GameStringText.ReplaceFontStylesVars.Should().BeTrue();
        rootOptions.GameStringText.PreserveFontConstantVars.Should().BeTrue();
        rootOptions.GameStringText.PreserveFontStyleVars.Should().BeTrue();
        rootOptions.GameStringText.RemoveLevelExpressions.Should().BeTrue();
    }

    [TestMethod]
    public async Task RootCommand_WithOnlyConstantVarsPreserved_DoesNotReplaceStyleVars()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--gs-replace-constant-vars",
            "--gs-preserve-constant-vars",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.GameStringText.ReplaceFontConstantVars.Should().BeTrue();
        rootOptions.GameStringText.ReplaceFontStylesVars.Should().BeFalse();
        rootOptions.GameStringText.PreserveFontConstantVars.Should().BeTrue();
        rootOptions.GameStringText.PreserveFontStyleVars.Should().BeFalse();
    }

    [TestMethod]
    public async Task RootCommand_WithOnlyStyleVarsPreserved_DoesNotReplaceConstantVars()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--gs-replace-style-vars",
            "--gs-preserve-style-vars",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.GameStringText.ReplaceFontConstantVars.Should().BeFalse();
        rootOptions.GameStringText.ReplaceFontStylesVars.Should().BeTrue();
        rootOptions.GameStringText.PreserveFontConstantVars.Should().BeFalse();
        rootOptions.GameStringText.PreserveFontStyleVars.Should().BeTrue();
    }

    [TestMethod]
    public async Task RootCommand_LocalizedTextOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--localized-text", "extract",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.LocalizedText.Should().Be(LocalizedTextOption.Extract);
    }

    [TestMethod]
    public async Task RootCommand_MapSpecificOptions_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--map-specific-json-output", "Normal",
            "--map-specific-empty-patch",
            "--map-specific-empty-directories",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.MapSpecificWriterJsonOutputType.Should().Be(MapSpecificWriterJsonOutputType.Normal);
        rootOptions.AllowEmptyMapSpecificPatchFiles.Should().BeTrue();
        rootOptions.AllowEmptyMapSpecificDirectories.Should().BeTrue();
    }

    [TestMethod]
    public async Task RootCommand_CustomConfigOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--custom-configs",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.ShowLoadedCustomConfigFiles.Should().BeTrue();
    }

    [TestMethod]
    public async Task RootCommand_MapDetailsOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--map-details",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.ShowMapDetails.Should().BeTrue();
    }

    [TestMethod]
    public async Task RootCommand_NoIndentOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--no-indent",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.JsonIndent.Should().BeFalse();
    }

    [TestMethod]
    public async Task RootCommand_ThreadsOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "-t", "4",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.Threads.Should().Be(4);
    }

    [TestMethod]
    [DataRow(29)]
    [DataRow(0)]
    public async Task RootCommand_HttpTimeoutOption_ExecutesSuccessfully(int httpTimeout)
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new()
        {
            TimeoutSeconds = httpTimeout,
        };
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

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
    public async Task RootCommand_NoHttpTimeoutOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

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
    public async Task RootCommand_DisableMapSpecificOption_ExecutesSuccessfully()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--no-map-specific",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        rootOptions.DisableMapSpecificJson.Should().BeTrue();
    }

    [TestMethod]
    public async Task RootCommand_WithShowHeroesVersionOption_PrintsVersionAndReturnsSuccess()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        _preLoaderService.GetHeroesVersion(Arg.Any<CancellationToken>()).Returns("2.55.3.90045");

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "game",
            "--storage-path", "TestGameDirectory",
            "--heroes-version",
        ],
        TestContext.CancellationToken);

        // assert
        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("2.55.3.90045");
        await _preLoaderService.DidNotReceive().Load(Arg.Any<CancellationToken>());
        await _mainService.DidNotReceive().Start(Arg.Any<CancellationToken>());
        _postCleanupService.DidNotReceive().Start();
        _resultSummaryService.DidNotReceive().PrintSummary();
    }

    [TestMethod]
    public async Task RootCommand_WithShowHeroesVersionOptionOnly_BypassesStoragePathValidationAndReturnsSuccess()
    {
        // arrange
        RootOptions rootOptions = new();
        _options.Value.Returns(rootOptions);

        HttpClientOptions httpClientOptions = new();
        _httpClientOptions.Value.Returns(httpClientOptions);

        _preLoaderService.GetHeroesVersion(Arg.Any<CancellationToken>()).Returns("2.55.3.90045");

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "--heroes-version",
        ],
        TestContext.CancellationToken);

        // assert
        result.ExitCode.Should().Be(0);
        result.Output.Should().Contain("2.55.3.90045");
        await _preLoaderService.DidNotReceive().Load(Arg.Any<CancellationToken>());
        await _mainService.DidNotReceive().Start(Arg.Any<CancellationToken>());
        _postCleanupService.DidNotReceive().Start();
        _resultSummaryService.DidNotReceive().PrintSummary();
    }

    [TestMethod]
    [DataRow("--no-cdn-cache")]
    [DataRow("--cdn-cache-max-size", "100")]
    [DataRow("--cdn-cache-max-unused-days", "10")]
    public void RootCommand_CDNCacheOptionForGameStorage_ReturnsError(string option, string? value = null)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = app.Run(
        [
            "game", "--storage-path", "TestGameDirectory",
            option,
            .. value is null ? Array.Empty<string>() : [value],
        ]);

        // assert
        result.ExitCode.Should().Be(-1);
        result.Output.Should().Contain($"{option} is only valid when storage-type is 'online'");
    }

    [TestMethod]
    [DataRow("--cdn-cache-max-size")]
    [DataRow("--cdn-cache-max-unused-days")]
    public void RootCommand_NegativeCDNCacheLimit_ReturnsError(string option)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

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
    public void RootCommand_CDNCacheLimitWithNoCDNCache_ReturnsError(string option)
    {
        // arrange
        CommandAppTester app = new();
        app.SetDefaultCommand<RootCommand>();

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
    public async Task RootCommand_NoCDNCacheOption_DisablesCDNCache()
    {
        // arrange
        CDNCacheOptions cdnCacheOptions = new();
        _cdnCacheOptions.Value.Returns(cdnCacheOptions);
        _options.Value.Returns(new RootOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "--no-cdn-cache",
        ],
        TestContext.CancellationToken);

        // assert
        await AssertCommandSuccessful(result);

        cdnCacheOptions.Enabled.Should().BeFalse();
    }

    [TestMethod]
    [DataRow(0, 0)]
    [DataRow(512, 7)]
    public async Task RootCommand_CDNCacheLimitOptions_SetsCDNCacheLimits(int maxSizeMB, int maxUnusedDays)
    {
        // arrange
        CDNCacheOptions cdnCacheOptions = new();
        _cdnCacheOptions.Value.Returns(cdnCacheOptions);
        _options.Value.Returns(new RootOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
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
    public async Task RootCommand_NoCDNCacheOptions_KeepsDefaults()
    {
        // arrange
        CDNCacheOptions cdnCacheOptions = new();
        _cdnCacheOptions.Value.Returns(cdnCacheOptions);
        _options.Value.Returns(new RootOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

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
    public async Task RootCommand_CancelledWhileLoading_PassesTokenAndReturnsError()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        _options.Value.Returns(new RootOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());
        _cdnCacheOptions.Value.Returns(new CDNCacheOptions());

        _preLoaderService.Load(cancellationTokenSource.Token).Returns(_ =>
        {
            cancellationTokenSource.Cancel();
            return Task.FromException(new OperationCanceledException(cancellationTokenSource.Token));
        });

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
        ],
        cancellationTokenSource.Token);

        // assert
        result.ExitCode.Should().Be(1);
        await _preLoaderService.Received(1).Load(cancellationTokenSource.Token);
        await _mainService.DidNotReceive().Start(Arg.Any<CancellationToken>());
        _postCleanupService.DidNotReceive().Start();
        _resultSummaryService.DidNotReceive().PrintSummary();
    }

    [TestMethod]
    public async Task RootCommand_CancelledWhileGettingHeroesVersion_PassesTokenAndReturnsError()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        _options.Value.Returns(new RootOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());
        _cdnCacheOptions.Value.Returns(new CDNCacheOptions());

        _preLoaderService.GetHeroesVersion(cancellationTokenSource.Token).Returns(_ =>
        {
            cancellationTokenSource.Cancel();
            return Task.FromException<string>(new OperationCanceledException(cancellationTokenSource.Token));
        });

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
            "--heroes-version",
        ],
        cancellationTokenSource.Token);

        // assert
        result.ExitCode.Should().Be(1);
        await _preLoaderService.Received(1).GetHeroesVersion(cancellationTokenSource.Token);
        await _preLoaderService.DidNotReceive().Load(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task RootCommand_OperationCanceledExceptionWithoutCancellation_IsNotTreatedAsCancelled()
    {
        // arrange
        _options.Value.Returns(new RootOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());
        _cdnCacheOptions.Value.Returns(new CDNCacheOptions());

        // a timeout is a TaskCanceledException that is not from the token
        _preLoaderService.Load(Arg.Any<CancellationToken>()).Returns(Task.FromException(new TaskCanceledException("timed out")));

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // as Program.cs does, so the exception reaches the caller
        app.Configure(config => config.PropagateExceptions());

        // act
        Func<Task> act = () => app.RunAsync(
        [
            "online",
        ],
        TestContext.CancellationToken);

        // assert
        await act.Should().ThrowAsync<TaskCanceledException>().WithMessage("timed out");
        await _mainService.DidNotReceive().Start(Arg.Any<CancellationToken>());
    }

    [TestMethod]
    public async Task RootCommand_StoppedByCancel_PrintsSummaryAndReturnsError()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        _options.Value.Returns(new RootOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());
        _cdnCacheOptions.Value.Returns(new CDNCacheOptions());

        // MainService handles the cancel itself, records it, and returns
        _mainService.Start(cancellationTokenSource.Token).Returns(_ =>
        {
            cancellationTokenSource.Cancel();
            _resultSummaryService.IsCancelled.Returns(true);
            return Task.CompletedTask;
        });

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
        ],
        cancellationTokenSource.Token);

        // assert
        result.ExitCode.Should().Be(1);
        _postCleanupService.Received(1).Start();
        _resultSummaryService.Received(1).PrintSummary();
    }

    [TestMethod]
    public async Task RootCommand_CancelledAfterAllWorkWasDone_ReturnsSuccess()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        _options.Value.Returns(new RootOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());
        _cdnCacheOptions.Value.Returns(new CDNCacheOptions());

        // the cancel comes after everything was written, so no service stopped early
        _postCleanupService.When(x => x.Start()).Do(_ => cancellationTokenSource.Cancel());

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
        ],
        cancellationTokenSource.Token);

        // assert
        await AssertCommandSuccessful(result);
    }

    [TestMethod]
    [DataRow(false, false, false, 0)]
    [DataRow(false, false, true, 2)]
    [DataRow(false, true, false, 1)]
    [DataRow(false, true, true, 1)]
    [DataRow(true, false, true, 1)]
    public async Task RootCommand_ResultSummary_PrintsSummaryAndReturnsExitCode(bool isCancelled, bool hasFailures, bool hasWarnings, int expectedExitCode)
    {
        // arrange
        _options.Value.Returns(new RootOptions());
        _httpClientOptions.Value.Returns(new HttpClientOptions());
        _cdnCacheOptions.Value.Returns(new CDNCacheOptions());

        _resultSummaryService.IsCancelled.Returns(isCancelled);
        _resultSummaryService.HasFailures.Returns(hasFailures);
        _resultSummaryService.HasWarnings.Returns(hasWarnings);

        TypeRegistrar registrar = new(GetServiceCollection());
        CommandAppTester app = new(registrar);
        app.SetDefaultCommand<RootCommand>();

        // act
        CommandAppResult result = await app.RunAsync(
        [
            "online",
        ],
        TestContext.CancellationToken);

        // assert
        result.ExitCode.Should().Be(expectedExitCode);
        _postCleanupService.Received(1).Start();
        _resultSummaryService.Received(1).PrintSummary();
    }

    private ServiceCollection GetServiceCollection()
    {
        ServiceCollection services = new();
        services.AddSingleton(_logger);
        services.AddSingleton(_options);
        services.AddSingleton(_httpClientOptions);
        services.AddSingleton(_cdnCacheOptions);
        services.AddSingleton(_console);
        services.AddSingleton(_preLoaderService);
        services.AddSingleton(_mainService);
        services.AddSingleton(_postCleanupService);
        services.AddSingleton(_resultSummaryService);

        return services;
    }

    private async Task AssertCommandSuccessful(CommandAppResult result)
    {
        result.ExitCode.Should().Be(0);
        await _preLoaderService.Received(1).Load(Arg.Any<CancellationToken>());
        await _mainService.Received(1).Start(Arg.Any<CancellationToken>());
        _postCleanupService.Received(1).Start();
        _resultSummaryService.Received(1).PrintSummary();
    }
}