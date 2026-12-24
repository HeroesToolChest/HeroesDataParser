using System.Diagnostics.CodeAnalysis;

namespace HeroesDataParser.Core;

public interface ISerializedDataStoreService
{
    JsonPatch? GetJsonDataPatch(DataType dataType, byte[] bytesToCompare);

    void AddSerializedData(DataType dataType, byte[] bytes);

    /// <summary>
    /// Adds a data type that was serialized, but whose data is not needed.
    /// </summary>
    /// <param name="dataType">The type of the data.</param>
    void AddDataType(DataType dataType);

    bool TryGetSerializedData(DataType dataType, [NotNullWhen(true)] out byte[]? bytes);

    void ClearAllSerializedData();

    /// <summary>
    /// Gets the data types from <see cref="AddSerializedData(DataType, byte[])"/> and <see cref="AddDataType(DataType)"/>.
    /// </summary>
    /// <returns>A collection of the data types.</returns>
    IEnumerable<DataType> GetDataTypesFromData();
}
