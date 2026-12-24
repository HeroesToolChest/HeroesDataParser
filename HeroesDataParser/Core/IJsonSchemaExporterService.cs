namespace HeroesDataParser.Core;

public interface IJsonSchemaExporterService
{
    /// <summary>
    /// Exports the JSON schemas of the selected data types.
    /// </summary>
    /// <returns><see langword="true"/> if all the schemas were exported; <see langword="false"/> if any was not.</returns>
    Task<bool> ExportDataSchema();

    /// <summary>
    /// Exports the JSON schema of the gamestrings file.
    /// </summary>
    /// <returns><see langword="true"/> if the schema was exported; otherwise <see langword="false"/>.</returns>
    Task<bool> ExportGameStringSchema();
}
