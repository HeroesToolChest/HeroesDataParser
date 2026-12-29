using Spectre.Console;

namespace HeroesDataParser.Infrastructure.JsonFileWriters.Tests;

[TestClass]
public class JsonDataFileWriterServiceAbilLinkTests
{
    private readonly ILogger<JsonDataFileWriterService> _logger;
    private readonly IAnsiConsole _console;
    private readonly IResultSummaryService _resultSummaryService;
    private readonly IGameStringSerializerService _gameStringSerializerService;

    public JsonDataFileWriterServiceAbilLinkTests()
    {
        _logger = Substitute.For<ILogger<JsonDataFileWriterService>>();
        _console = Substitute.For<IAnsiConsole>();
        _resultSummaryService = Substitute.For<IResultSummaryService>();
        _gameStringSerializerService = Substitute.For<IGameStringSerializerService>();
    }

    [TestMethod]
    public async Task WriteAbilLinks_HasItems_CreatesJsonFileInIndexOrder()
    {
        // arrange
        RootOptions rootOptions = GetRootOptions(nameof(WriteAbilLinks_HasItems_CreatesJsonFileInIndexOrder));
        ISerializedDataStoreService serializedDataStoreService = Substitute.For<ISerializedDataStoreService>();
        JsonDataFileWriterService service = GetService(rootOptions, serializedDataStoreService);

        SortedDictionary<int, string> idsByAbilLink = new()
        {
            [10] = "AlarakDiscordStrike",
            [2] = "MoveAbil",
            [1] = "AttackAbil",
        };

        string expectedFilePath = Path.Combine(rootOptions.OutputDirectory, "data", $"abillinkdata_{rootOptions.BuildNumber}.json");

        // act
        await service.WriteAbilLinks(idsByAbilLink);

        // assert
        serializedDataStoreService.Received(1).AddSerializedData(DataType.AbilLinkData, Arg.Any<byte[]>());
        _ = _resultSummaryService.Received(1).JsonDataFilesWritten;
        _ = _resultSummaryService.Received(1).JsonDataFilesTotal;

        File.Exists(expectedFilePath).Should().BeTrue();

        string text = File.ReadAllText(expectedFilePath);
        text.Should().Be(
            """
            {
              "meta": {
                "heroesVersion": "2.23.2345.34566",
                "hdpVersion": "6.0.0",
                "itemsType": "Data",
                "dataType": "AbilLinkData",
                "localizedText": "None",
                "totalItems": 3
              },
              "items": {
                "1": "AttackAbil",
                "2": "MoveAbil",
                "10": "AlarakDiscordStrike"
              }
            }
            """.ReplaceLineEndings("\n"));

        using AbilLinkDataDocument document = AbilLinkDataDocument.Load(JsonDocument.Parse(text));
        document.GetAbilLinkId(10).Should().Be("AlarakDiscordStrike");
        document.GetAbilLink("MoveAbil").Should().Be(2);
    }

    [TestMethod]
    [DataRow(LocalizedTextOption.None)]
    [DataRow(LocalizedTextOption.Extract)]
    [DataRow(LocalizedTextOption.Copy)]
    public async Task WriteAbilLinks_AnyLocalizedTextOption_FileNameHasNoLocale(LocalizedTextOption localizedTextOption)
    {
        // arrange
        RootOptions rootOptions = GetRootOptions($"{nameof(WriteAbilLinks_AnyLocalizedTextOption_FileNameHasNoLocale)}_{localizedTextOption}");
        rootOptions.LocalizedText = localizedTextOption;
        rootOptions.CurrentLocale = StormLocale.DEDE;

        JsonDataFileWriterService service = GetService(rootOptions, Substitute.For<ISerializedDataStoreService>());

        SortedDictionary<int, string> idsByAbilLink = new()
        {
            [1] = "AttackAbil",
        };

        string dataDirectory = Path.Combine(rootOptions.OutputDirectory, "data");

        // act
        await service.WriteAbilLinks(idsByAbilLink);

        // assert
        Directory.GetFiles(dataDirectory).Select(Path.GetFileName).Should().Equal($"abillinkdata_{rootOptions.BuildNumber}.json");

        using JsonDocument jsonDocument = JsonDocument.Parse(File.ReadAllText(Path.Combine(dataDirectory, $"abillinkdata_{rootOptions.BuildNumber}.json")));
        JsonElement meta = jsonDocument.RootElement.GetProperty("meta");
        meta.GetProperty("localizedText").GetString().Should().Be("None");
        meta.TryGetProperty("gameStringText", out _).Should().BeFalse();
    }

    [TestMethod]
    public async Task WriteAbilLinks_NoItems_NoFileCreated()
    {
        // arrange
        RootOptions rootOptions = GetRootOptions(nameof(WriteAbilLinks_NoItems_NoFileCreated));
        ISerializedDataStoreService serializedDataStoreService = Substitute.For<ISerializedDataStoreService>();
        JsonDataFileWriterService service = GetService(rootOptions, serializedDataStoreService);

        // act
        await service.WriteAbilLinks([]);

        // assert
        serializedDataStoreService.DidNotReceiveWithAnyArgs().AddSerializedData(default!, default!);
        _ = _resultSummaryService.DidNotReceive().JsonDataFilesWritten;
        Directory.Exists(Path.Combine(rootOptions.OutputDirectory, "data")).Should().BeFalse();
    }

    [TestMethod]
    public async Task WriteAbilLinksToMapSpecific_MapAddsAbilLinks_CreatesPatchAndNormalFiles()
    {
        // arrange
        RootOptions rootOptions = GetRootOptions(nameof(WriteAbilLinksToMapSpecific_MapAddsAbilLinks_CreatesPatchAndNormalFiles));
        rootOptions.MapSpecificWriterJsonOutputType = MapSpecificWriterJsonOutputType.Normal | MapSpecificWriterJsonOutputType.Patch;

        // a real store, so the patch is worked out from the base file
        SerializedDataStoreService serializedDataStoreService = new(Substitute.For<ILogger<SerializedDataStoreService>>());
        JsonDataFileWriterService service = GetService(rootOptions, serializedDataStoreService);

        SortedDictionary<int, string> baseIdsByAbilLink = new()
        {
            [1] = "AttackAbil",
            [2] = "MoveAbil",
        };

        SortedDictionary<int, string> mapIdsByAbilLink = new()
        {
            [1] = "AttackAbil",
            [2] = "MoveAbil",
            [3] = "MapMercCampCapture",
            [12] = "MapTributeCollect",
        };

        Map map = new("map name!_yes?");
        string mapDirectory = Path.Combine(rootOptions.OutputDirectory, "data", "maps", map.NormalizedId);

        // act
        await service.WriteAbilLinks(baseIdsByAbilLink);
        await service.WriteAbilLinksToMapSpecific(map, mapIdsByAbilLink);

        // assert
        string normalFilePath = Path.Combine(mapDirectory, $"abillinkdata_{rootOptions.BuildNumber}.json");
        string patchFilePath = Path.Combine(mapDirectory, $"abillinkdata_{rootOptions.BuildNumber}.patch.json");

        File.Exists(normalFilePath).Should().BeTrue();
        File.Exists(patchFilePath).Should().BeTrue();

        using (AbilLinkDataDocument document = AbilLinkDataDocument.Load(JsonDocument.Parse(File.ReadAllText(normalFilePath))))
        {
            document.Meta.MapName.Should().Be(map.Id);
            document.Count.Should().Be(4);
            document.GetAbilLinkId(12).Should().Be("MapTributeCollect");
        }

        using JsonDocument patchDocument = JsonDocument.Parse(File.ReadAllText(patchFilePath));
        List<(string? Op, string? Path)> operations = [.. patchDocument.RootElement.EnumerateArray().Select(x => (x.GetProperty("op").GetString(), x.GetProperty("path").GetString()))];

        // the base indexes do not move, so the map's ability links are only added
        operations.Where(x => x.Path!.StartsWith("/items/", StringComparison.Ordinal)).Should().BeEquivalentTo(
            [
                ("add", "/items/3"),
                ("add", "/items/12"),
            ]);
    }

    [TestMethod]
    public async Task WriteAbilLinksToMapSpecific_OutputTypeNone_NoFileCreated()
    {
        // arrange
        RootOptions rootOptions = GetRootOptions(nameof(WriteAbilLinksToMapSpecific_OutputTypeNone_NoFileCreated));
        rootOptions.MapSpecificWriterJsonOutputType = MapSpecificWriterJsonOutputType.None;

        JsonDataFileWriterService service = GetService(rootOptions, Substitute.For<ISerializedDataStoreService>());

        SortedDictionary<int, string> idsByAbilLink = new()
        {
            [1] = "AttackAbil",
        };

        // act
        await service.WriteAbilLinksToMapSpecific(new Map("map name!_yes?"), idsByAbilLink);

        // assert
        _ = _resultSummaryService.DidNotReceive().JsonDataFilesWritten;
        Directory.Exists(Path.Combine(rootOptions.OutputDirectory, "data")).Should().BeFalse();
    }

    private static RootOptions GetRootOptions(string testName)
    {
        string outputDirectory = Path.Combine(TestConstants.TestDirectory, testName);

        if (Directory.Exists(outputDirectory))
            Directory.Delete(outputDirectory, true);

        return new RootOptions()
        {
            OutputDirectory = outputDirectory,
            LocalizedText = LocalizedTextOption.None,
            CurrentLocale = StormLocale.ENUS,
            HeroesVersion = new HeroesVersionOptions
            {
                Major = 2,
                Minor = 23,
                Revision = 2345,
                Build = 34566,
                IsPtr = false,
            },
            AppVersion = "6.0.0",
            JsonIndent = true,
        };
    }

    private JsonDataFileWriterService GetService(RootOptions rootOptions, ISerializedDataStoreService serializedDataStoreService)
    {
        OptionsWrapper<RootOptions> options = new(rootOptions);
        JsonSerializerOptionService jsonSerializerOptionService = new(options, _gameStringSerializerService); // create real instance

        return new JsonDataFileWriterService(_logger, options, _console, serializedDataStoreService, jsonSerializerOptionService, _resultSummaryService);
    }
}
