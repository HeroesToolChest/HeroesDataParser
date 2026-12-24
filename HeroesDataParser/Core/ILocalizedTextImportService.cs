namespace HeroesDataParser.Core;

public interface ILocalizedTextImportService
{
    /// <summary>
    /// Imports the gamestrings of a gamestrings file into a data file.
    /// </summary>
    /// <returns><see langword="true"/> if the data file was written or it has no gamestrings to import; otherwise <see langword="false"/>.</returns>
    Task<bool> ImportGameStrings();
}
