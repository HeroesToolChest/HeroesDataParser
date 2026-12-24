namespace HeroesDataParser.Core;

public interface IPortraitExtractService
{
    /// <summary>
    /// Extracts the portraits of a texture sheet.
    /// </summary>
    /// <returns><see langword="true"/> if any portrait was extracted; otherwise <see langword="false"/>.</returns>
    Task<bool> Extract();

    void DisplayAvailablePortraits();
}
