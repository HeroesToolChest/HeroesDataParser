namespace HeroesDataParser.Core;

public interface ILocalizedTextExportService
{
    /// <summary>
    /// Exports the gamestrings of a data file to a gamestrings file.
    /// </summary>
    /// <returns><see langword="true"/> if the files were written or there are no gamestrings to export; otherwise <see langword="false"/>.</returns>
    Task<bool> ExportGameStrings();
}
