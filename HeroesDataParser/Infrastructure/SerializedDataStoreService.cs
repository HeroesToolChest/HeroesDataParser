using System.Diagnostics.CodeAnalysis;

namespace HeroesDataParser.Infrastructure;

public class SerializedDataStoreService : ISerializedDataStoreService
{
    private readonly ILogger<SerializedDataStoreService> _logger;

    private readonly Dictionary<DataType, byte[]> _serializedDataByDataType = [];

    // includes the data types that have no serialized data, see AddDataType
    private readonly HashSet<DataType> _dataTypes = [];

    // the parsed base data, kept so each map's patch does not parse it again; creating a patch does not change it
    private readonly Dictionary<DataType, JsonNode?> _baseJsonNodeByDataType = [];

    public SerializedDataStoreService(ILogger<SerializedDataStoreService> logger)
    {
        _logger = logger;
    }

    // dataType is for looking up the original (existing) data, bytes is the new data to compare against
    public JsonPatch? GetJsonDataPatch(DataType dataType, byte[] bytesToCompare)
    {
        if (!_serializedDataByDataType.TryGetValue(dataType, out byte[]? baseBytes))
        {
            _logger.LogWarning("No serialized data found for type {Type}", dataType);
            return null;
        }

        if (!_baseJsonNodeByDataType.TryGetValue(dataType, out JsonNode? baseJson))
        {
            baseJson = JsonNode.Parse(baseBytes);
            _baseJsonNodeByDataType[dataType] = baseJson;
        }

        JsonNode? newJson = JsonNode.Parse(bytesToCompare);

        return baseJson.CreatePatch(newJson);
    }

    public void AddSerializedData(DataType dataType, byte[] bytes)
    {
        _serializedDataByDataType[dataType] = bytes;
        _baseJsonNodeByDataType.Remove(dataType);
        _dataTypes.Add(dataType);
    }

    public void AddDataType(DataType dataType)
    {
        _dataTypes.Add(dataType);
    }

    public bool TryGetSerializedData(DataType dataType, [NotNullWhen(true)] out byte[]? bytes)
    {
        return _serializedDataByDataType.TryGetValue(dataType, out bytes);
    }

    public void ClearAllSerializedData()
    {
        _serializedDataByDataType.Clear();
        _baseJsonNodeByDataType.Clear();
        _dataTypes.Clear();
    }

    public IEnumerable<DataType> GetDataTypesFromData() => _dataTypes;
}
