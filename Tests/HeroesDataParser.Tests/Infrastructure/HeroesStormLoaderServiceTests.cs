using Spectre.Console;

namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public sealed class HeroesStormLoaderServiceTests : IDisposable
{
    private const string CustomUnitId = "HdpCancelTestUnit";

    private readonly ILogger<HeroesStormLoaderService> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly ICustomConfigurationService _customConfigurationService;
    private readonly ICASCStorageService _cascStorageService;

    private readonly string _modsDirectory;
    private readonly LoadedConfiguration _loadedConfiguration;

    public HeroesStormLoaderServiceTests()
    {
        _logger = Substitute.For<ILogger<HeroesStormLoaderService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _customConfigurationService = Substitute.For<ICustomConfigurationService>();
        _cascStorageService = Substitute.For<ICASCStorageService>();

        // an empty extracted 'mods' directory, so the base storm mods load no files, plus one custom data file
        _modsDirectory = Path.Join(Path.GetTempPath(), $"hdp-{nameof(HeroesStormLoaderServiceTests)}-{Guid.NewGuid():N}");
        Directory.CreateDirectory(_modsDirectory);

        string customDataFilePath = Path.Join(_modsDirectory, "custom.xml");
        File.WriteAllText(customDataFilePath, $"<Catalog><CUnit id=\"{CustomUnitId}\" /></Catalog>");

        _customConfigurationService.SelectedCustomDataFilePaths.Returns([customDataFilePath]);

        _options.Value.Returns(new RootOptions
        {
            StorageLoad = new StorageLoadOptions
            {
                Type = StorageType.Mods,
                Path = _modsDirectory,
            },
        });

        _loadedConfiguration = new LoadedConfiguration
        {
            ModsInfoFile = new ModsInfoFile
            {
                Version = "2.57.1.98858",
                IsPtr = false,
                HdpVersion = "test",
                ExtractedDate = DateTimeOffset.UnixEpoch,
            },
        };
    }

    public void Dispose()
    {
        Directory.Delete(_modsDirectory, true);
    }

    [TestMethod]
    public async Task Load_NotCancelled_LoadsStormModsAndCustomMod()
    {
        // arrange
        using HeroesStormLoaderService service = CreateService(new TestConsole());

        // act
        await service.Load(_loadedConfiguration);

        // assert
        service.HeroesLoader.IsStormModsLoaded.Should().BeTrue();
        service.HeroesLoader.StormCatalog.ElementExists("Unit", CustomUnitId).Should().BeTrue();
    }

    [TestMethod]
    public async Task Load_AlreadyCancelled_StopsBeforeStormModsLoad()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.Cancel();

        TestConsole console = new();

        using HeroesStormLoaderService service = CreateService(console);

        // act
        Func<Task> act = () => service.Load(_loadedConfiguration, cancellationTokenSource.Token);

        // assert
        await act.Should().ThrowAsync<OperationCanceledException>();

        // the check after opening the storage stops it, so the storm mods load is not started
        console.Output.Should().NotContain("Loading data from stormmods");
        service.HeroesLoader.IsStormModsLoaded.Should().BeFalse();
        service.HeroesLoader.StormCatalog.ElementExists("Unit", CustomUnitId).Should().BeFalse();
    }

    [TestMethod]
    public async Task Load_CancelledJustBeforeStormModsLoad_StormModsLoadStops()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        // written after the check that follows opening the storage, so only the token given to the storm mods load sees the cancel
        CancelOnOutputConsole console = new("Loading data from stormmods", cancellationTokenSource);

        using HeroesStormLoaderService service = CreateService(console);

        // act
        Func<Task> act = () => service.Load(_loadedConfiguration, cancellationTokenSource.Token);

        // assert
        await act.Should().ThrowAsync<OperationCanceledException>();

        service.HeroesLoader.IsStormModsLoaded.Should().BeFalse();
        service.HeroesLoader.StormCatalog.ElementExists("Unit", CustomUnitId).Should().BeFalse();
    }

    private HeroesStormLoaderService CreateService(IAnsiConsole console) => new(
        _logger,
        _options,
        console,
        _customConfigurationService,
        _cascStorageService);
}
