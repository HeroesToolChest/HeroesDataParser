using System.Text.Json.Nodes;

namespace HeroesDataParser.Infrastructure.Tests;

[TestClass]
public class SerializedDataStoreServiceTests
{
    private static readonly byte[] _baseBytes = """{"meta":{"totalItems":2},"items":{"hero1":{"life":100},"hero2":{"life":200}}}"""u8.ToArray();

    private readonly ILogger<SerializedDataStoreService> _logger;

    public SerializedDataStoreServiceTests()
    {
        _logger = Substitute.For<ILogger<SerializedDataStoreService>>();
    }

    [TestMethod]
    public void GetJsonDataPatch_NoBaseData_ReturnsNull()
    {
        // arrange
        SerializedDataStoreService service = new(_logger);

        // act
        JsonPatch? jsonPatch = service.GetJsonDataPatch(DataType.HeroData, _baseBytes);

        // assert
        jsonPatch.Should().BeNull();
    }

    [TestMethod]
    public void GetJsonDataPatch_SeveralMaps_EachPatchIsAgainstTheBase()
    {
        // arrange
        SerializedDataStoreService service = new(_logger);
        service.AddSerializedData(DataType.HeroData, _baseBytes);

        byte[] firstMapBytes = """{"meta":{"totalItems":2,"mapName":"Map1"},"items":{"hero1":{"life":150},"hero2":{"life":200}}}"""u8.ToArray();
        byte[] secondMapBytes = """{"meta":{"totalItems":1,"mapName":"Map2"},"items":{"hero2":{"life":250}}}"""u8.ToArray();

        // act
        JsonPatch? firstPatch = service.GetJsonDataPatch(DataType.HeroData, firstMapBytes);
        JsonPatch? secondPatch = service.GetJsonDataPatch(DataType.HeroData, secondMapBytes);
        JsonPatch? firstPatchAgain = service.GetJsonDataPatch(DataType.HeroData, firstMapBytes);

        // assert
        GetPatchJson(firstPatch).Should().Be(GetExpectedPatchJson(_baseBytes, firstMapBytes));
        GetPatchJson(secondPatch).Should().Be(GetExpectedPatchJson(_baseBytes, secondMapBytes));
        GetPatchJson(firstPatchAgain).Should().Be(GetPatchJson(firstPatch));
    }

    [TestMethod]
    public void GetJsonDataPatch_BaseDataReplaced_PatchIsAgainstTheNewBase()
    {
        // arrange
        SerializedDataStoreService service = new(_logger);
        service.AddSerializedData(DataType.HeroData, _baseBytes);

        byte[] newBaseBytes = """{"meta":{"totalItems":1},"items":{"hero1":{"life":300}}}"""u8.ToArray();
        byte[] mapBytes = """{"meta":{"totalItems":1,"mapName":"Map1"},"items":{"hero1":{"life":350}}}"""u8.ToArray();

        _ = service.GetJsonDataPatch(DataType.HeroData, mapBytes);

        // act
        service.AddSerializedData(DataType.HeroData, newBaseBytes);
        JsonPatch? jsonPatch = service.GetJsonDataPatch(DataType.HeroData, mapBytes);

        // assert
        GetPatchJson(jsonPatch).Should().Be(GetExpectedPatchJson(newBaseBytes, mapBytes));
    }

    [TestMethod]
    public void GetJsonDataPatch_AllDataCleared_ReturnsNull()
    {
        // arrange
        SerializedDataStoreService service = new(_logger);
        service.AddSerializedData(DataType.HeroData, _baseBytes);

        _ = service.GetJsonDataPatch(DataType.HeroData, _baseBytes);

        // act
        service.ClearAllSerializedData();
        JsonPatch? jsonPatch = service.GetJsonDataPatch(DataType.HeroData, _baseBytes);

        // assert
        jsonPatch.Should().BeNull();
    }

    [TestMethod]
    public void GetJsonDataPatch_AllDataClearedThenAdded_PatchIsAgainstTheNewBase()
    {
        // arrange
        SerializedDataStoreService service = new(_logger);
        service.AddSerializedData(DataType.HeroData, _baseBytes);

        byte[] newBaseBytes = """{"meta":{"totalItems":1},"items":{"hero1":{"life":300}}}"""u8.ToArray();
        byte[] mapBytes = """{"meta":{"totalItems":1,"mapName":"Map1"},"items":{"hero1":{"life":350}}}"""u8.ToArray();

        _ = service.GetJsonDataPatch(DataType.HeroData, mapBytes);

        // act
        service.ClearAllSerializedData();
        service.AddSerializedData(DataType.HeroData, newBaseBytes);
        JsonPatch? jsonPatch = service.GetJsonDataPatch(DataType.HeroData, mapBytes);

        // assert
        GetPatchJson(jsonPatch).Should().Be(GetExpectedPatchJson(newBaseBytes, mapBytes));
    }

    [TestMethod]
    public void GetDataTypesFromData_SerializedDataAndDataTypeAdded_ReturnsBoth()
    {
        // arrange
        SerializedDataStoreService service = new(_logger);

        // act
        service.AddSerializedData(DataType.HeroData, _baseBytes);
        service.AddDataType(DataType.HeroData);
        service.AddDataType(DataType.UnitData);

        // assert
        service.GetDataTypesFromData().Should().BeEquivalentTo([DataType.HeroData, DataType.UnitData]);
        service.TryGetSerializedData(DataType.HeroData, out _).Should().BeTrue();
        service.TryGetSerializedData(DataType.UnitData, out _).Should().BeFalse();
    }

    [TestMethod]
    public void GetDataTypesFromData_AllDataCleared_ReturnsEmpty()
    {
        // arrange
        SerializedDataStoreService service = new(_logger);
        service.AddSerializedData(DataType.HeroData, _baseBytes);
        service.AddDataType(DataType.UnitData);

        // act
        service.ClearAllSerializedData();

        // assert
        service.GetDataTypesFromData().Should().BeEmpty();
    }

    private static string GetPatchJson(JsonPatch? jsonPatch) => JsonSerializer.Serialize(jsonPatch);

    private static string GetExpectedPatchJson(byte[] baseBytes, byte[] newBytes) => GetPatchJson(JsonNode.Parse(baseBytes).CreatePatch(JsonNode.Parse(newBytes)));
}
