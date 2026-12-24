using Spectre.Console;

namespace HeroesDataParser.Infrastructure.Extractors.Tests;

[TestClass]
public class MapDataExtractorServiceTests
{
    private readonly ILogger<MapDataExtractorService> _logger;
    private readonly IOptions<RootOptions> _options;
    private readonly IAnsiConsole _console;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;
    private readonly IDataParser<Map> _mapDataParser;
    private readonly IResultSummaryService _resultSummaryService;

    private readonly HeroesLoader _heroesLoader;

    public MapDataExtractorServiceTests()
    {
        _logger = Substitute.For<ILogger<MapDataExtractorService>>();
        _options = Substitute.For<IOptions<RootOptions>>();
        _options.Value.Returns(new RootOptions());
        _console = new TestConsole();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();
        _mapDataParser = Substitute.For<IDataParser<Map>>();
        _resultSummaryService = Substitute.For<IResultSummaryService>();

        // two custom maps without map files, which load no data
        _heroesLoader = HeroesLoader.LoadWithEmpty();
        _heroesLoader.LoadCustomMod(new ManualModLoader("maps")
            .AddStormMaps(
            [
                CreateStormMap("Map One"),
                CreateStormMap("Map Two"),
            ]));

        _heroesStormLoaderService.HeroesLoader.Returns(_heroesLoader);

        _mapDataParser.Parse(Arg.Any<string>()).Returns(callInfo => new Map(callInfo.Arg<string>()));
    }

    [TestMethod]
    public async Task Extract_NotCancelled_ParsesEveryMapAndUnloadsTheLastOne()
    {
        // arrange
        MapDataExtractorService service = CreateService();

        // act
        SortedDictionary<string, Map> maps = await service.Extract(_ => Task.CompletedTask);

        // assert
        maps.Keys.Should().BeEquivalentTo(["Map One", "Map Two"]);
        _heroesLoader.LoadedMapTitle.Should().BeNull();
    }

    [TestMethod]
    public async Task Extract_MapDetailsAndMapNotAdded_HeadersShowPositionOfEveryMap()
    {
        // arrange
        _options.Value.Returns(new RootOptions()
        {
            CurrentLocale = StormLocale.FRFR,
            Localizations = [StormLocale.ENUS, StormLocale.FRFR],
            ShowMapDetails = true,
        });
        _mapDataParser.Parse("Map One").Returns((Map?)null);

        TestConsole console = new();
        MapDataExtractorService service = CreateService(console);

        // act
        await service.Extract(_ => Task.CompletedTask);

        // assert
        console.Output.Should().Contain("[ Map: Map One ... 1 of 2 ] FRFR (2 of 2)")
            .And.Contain("[ Map: Map Two ... 2 of 2 ] FRFR (2 of 2)")
            .And.Contain("[frfr|(all maps)] Finished parsing map data...1 / 1");
    }

    [TestMethod]
    public async Task Extract_NoMapDetails_DisplaysOneLinePerMapWithItsOwnCounts()
    {
        // arrange
        _options.Value.Returns(new RootOptions()
        {
            CurrentLocale = StormLocale.FRFR,
            MapSpecificWriterJsonOutputType = MapSpecificWriterJsonOutputType.Patch,
        });

        TestConsole console = new();
        console.Profile.Width = 200;

        ResultSummaryService resultSummaryService = new(Substitute.For<ILogger<ResultSummaryService>>(), _options, console);

        // the base data, which is not counted in the first map
        resultSummaryService.AddSummaryDataItem("Hero", 1, 2, StormLocale.FRFR);
        resultSummaryService.JsonDataFilesTotal = 5;
        resultSummaryService.JsonDataFilesWritten = 4;

        MapDataExtractorService service = CreateService(console, resultSummaryService);

        // act
        await service.Extract(map =>
        {
            if (map.Id == "Map One")
            {
                resultSummaryService.AddSummaryDataItem("Hero", 91, 91, StormLocale.FRFR, map.Id);
                resultSummaryService.AddSummaryDataItem("Unit", 5, 5, StormLocale.FRFR, map.Id);
                resultSummaryService.JsonDataFilesTotal += 2;
                resultSummaryService.JsonDataFilesWritten += 2;
                resultSummaryService.GameStringFilesTotal++;
                resultSummaryService.GameStringFilesWritten++;
            }
            else
            {
                resultSummaryService.AddSummaryDataItem("Unit", 410, 412, StormLocale.FRFR, map.Id);
                resultSummaryService.JsonDataFilesTotal += 2;
                resultSummaryService.JsonDataFilesWritten++;
            }

            return Task.CompletedTask;
        });

        // assert
        string[] lines = [.. console.Lines.Where(x => x.StartsWith("[frfr]", StringComparison.Ordinal))];

        lines.Should().HaveCount(2);
        lines[0].Should().MatchRegex(@"^\[frfr\] 1/2 Map One 2 types, 3 patch files \(\d+s \d+ms\)$");
        lines[1].Should().MatchRegex(@"^\[frfr\] 2/2 Map Two 1 type, 1 patch file, \S+\s+Unit 410 / 412, \S+\s+1 patch file not written \(\d+s \d+ms\)$");
        console.Output.Should().NotContain("xml files loaded").And.NotContain("Map: ");
    }

    [TestMethod]
    public async Task Extract_NoMapDetailsAndMapsNotParsed_LinesShowWhy()
    {
        // arrange
        _mapDataParser.Parse("Map One").Returns(_ => throw new InvalidOperationException("test error"));
        _mapDataParser.Parse("Map Two").Returns((Map?)null);

        TestConsole console = new();
        MapDataExtractorService service = CreateService(console);

        // act
        await service.Extract(_ => Task.CompletedTask);

        // assert
        console.Lines.Should().ContainSingle(x => x.StartsWith("[enus] 1/2 Map One") && x.EndsWith("Failed to parse, check logs for more details"))
            .And.ContainSingle(x => x == "[enus] 2/2 Map Two No map data found, skipped");
    }

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public async Task Extract_MapParserThrows_SummaryHasFailures(bool isThrown)
    {
        // arrange
        if (isThrown)
            _mapDataParser.Parse("Map One").Returns(_ => throw new InvalidOperationException());

        ResultSummaryService resultSummaryService = new(Substitute.For<ILogger<ResultSummaryService>>(), _options, _console);
        MapDataExtractorService service = new(_logger, _options, _console, _heroesStormLoaderService, _mapDataParser, resultSummaryService);

        // act
        await service.Extract(_ => Task.CompletedTask);

        // assert
        resultSummaryService.HasFailures.Should().Be(isThrown);
    }

    [TestMethod]
    public async Task Extract_NoMapDetailsAndMapSpecificJsonDisabled_LinesHaveNoCounts()
    {
        // arrange
        _options.Value.Returns(new RootOptions() { DisableMapSpecificJson = true });

        TestConsole console = new();
        MapDataExtractorService service = CreateService(console);

        // act
        await service.Extract(_ => Task.CompletedTask);

        // assert
        console.Output.Should().MatchRegex(@"\[enus\] 1/2 Map One \(\d+s \d+ms\)");
        console.Output.Should().NotContain("type").And.NotContain("file");
    }

    [TestMethod]
    public async Task Extract_NoMapDetailsAndDataParsersThrow_MapLineIsEnded()
    {
        // arrange
        TestConsole console = new();
        MapDataExtractorService service = CreateService(console);

        // act
        Func<Task> act = () => service.Extract(_ => throw new InvalidOperationException("test error"));

        // assert
        await act.Should().ThrowAsync<InvalidOperationException>();
        console.Output.Should().EndWith("[enus] 1/2 Map One \n");
    }

    [TestMethod]
    public async Task Extract_CancelledDuringFirstMap_DoesNotLoadNextMapAndUnloadsTheMap()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        string? loadedMapTitleWhenCancelled = null;

        MapDataExtractorService service = CreateService();

        // act
        Func<Task> act = () => service.Extract(
            _ =>
            {
                loadedMapTitleWhenCancelled = _heroesLoader.LoadedMapTitle;
                cancellationTokenSource.Cancel();

                return Task.CompletedTask;
            },
            cancellationTokenSource.Token);

        // assert
        await act.Should().ThrowAsync<OperationCanceledException>();

        loadedMapTitleWhenCancelled.Should().Be("Map One");
        _mapDataParser.Received(1).Parse("Map One");
        _mapDataParser.DidNotReceive().Parse("Map Two");
        _heroesLoader.LoadedMapTitle.Should().BeNull();
        _resultSummaryService.DidNotReceive().AddSummaryDataItem(Arg.Any<string>(), Arg.Any<int>(), Arg.Any<int>(), Arg.Any<StormLocale>(), Arg.Any<string?>());
    }

    [TestMethod]
    public async Task Extract_CancelledJustBeforeMapLoad_MapLoadStops()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();

        _options.Value.Returns(new RootOptions() { ShowMapDetails = true });

        // written after the loop's own check, so only the token given to the map load sees the cancel
        CancelOnOutputConsole console = new("Loading 'Map One' mod", cancellationTokenSource);

        MapDataExtractorService service = CreateService(console);

        // act
        Func<Task> act = () => service.Extract(_ => Task.CompletedTask, cancellationTokenSource.Token);

        // assert
        await act.Should().ThrowAsync<OperationCanceledException>();

        console.Output.Should().NotContain("xml files loaded");
        _mapDataParser.DidNotReceive().Parse(Arg.Any<string>());
        _heroesLoader.LoadedMapTitle.Should().BeNull();
    }

    [TestMethod]
    public async Task Extract_AlreadyCancelled_DepotCacheLoadStops()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.Cancel();

        // a mods directory whose depot cache has one file, which is not a map, so it finds no maps: only the token given to the depot cache load
        // can stop Extract, since the loop's own check never runs
        string modsDirectory = Path.Join(Path.GetTempPath(), $"hdp-{nameof(MapDataExtractorServiceTests)}-{Guid.NewGuid():N}");
        string depotCacheDirectory = Path.Join(modsDirectory, "core.stormmod", "base.stormdata", "depotcache");
        Directory.CreateDirectory(depotCacheDirectory);
        File.WriteAllText(Path.Join(depotCacheDirectory, "notamap.s2mv"), "not a map");

        try
        {
            HeroesLoader fileHeroesLoader = HeroesLoader.LoadWithFile(modsDirectory);
            _heroesStormLoaderService.HeroesLoader.Returns(fileHeroesLoader);

            MapDataExtractorService service = CreateService();

            // act
            Func<Task> act = () => service.Extract(_ => Task.CompletedTask, cancellationTokenSource.Token);

            // assert
            await act.Should().ThrowAsync<OperationCanceledException>();

            _mapDataParser.DidNotReceive().Parse(Arg.Any<string>());
        }
        finally
        {
            Directory.Delete(modsDirectory, true);
        }
    }

    [TestMethod]
    public async Task Extract_AlreadyCancelled_LoadsNoMap()
    {
        // arrange
        using CancellationTokenSource cancellationTokenSource = new();
        cancellationTokenSource.Cancel();

        MapDataExtractorService service = CreateService();

        // act
        Func<Task> act = () => service.Extract(_ => Task.CompletedTask, cancellationTokenSource.Token);

        // assert
        await act.Should().ThrowAsync<OperationCanceledException>();

        _mapDataParser.DidNotReceive().Parse(Arg.Any<string>());
        _heroesLoader.LoadedMapTitle.Should().BeNull();
    }

    private static StormMap CreateStormMap(string name)
    {
        string id = name.Replace(" ", string.Empty, StringComparison.Ordinal);

        return new StormMap
        {
            Name = name,
            MapId = id,
            MapLink = id,
            MapSize = new(100, 100),
            NameByLocale = new Dictionary<StormLocale, string>
            {
                [StormLocale.ENUS] = name,
            },
            LoadingScreenImagePath = Path.Join("Assets", "Textures", "test-default.dds"),
            LayoutFilePath = "TestLayoutFiles/NonExists.StormLayout",
            LayoutLoadingScreenFrame = "ScreenMapLoading",
            ReplayPreviewImagePath = Path.Join("Textures", "test-default.dds"),
            CustomMinimapImagePath = Path.Join("Textures", "test-default.dds"),
            MinimapHoverImagePath = Path.Join("Textures", "test-default.dds"),
            S2MAFilePath = $"Maps/{id}/{id}.s2ma",
            S2MVFilePath = $"Maps/{id}/{id}.s2mv",
        };
    }

    private MapDataExtractorService CreateService(IAnsiConsole? console = null, IResultSummaryService? resultSummaryService = null) => new(
        _logger,
        _options,
        console ?? _console,
        _heroesStormLoaderService,
        _mapDataParser,
        resultSummaryService ?? _resultSummaryService);
}
