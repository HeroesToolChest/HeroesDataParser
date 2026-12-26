namespace HeroesDataParser.Core;

public interface IPortraitExtractService
{
    /// <summary>
    /// Loads the reward portraits data file. Must be called before any of the other methods. An error is displayed if the file can't be used.
    /// </summary>
    /// <returns><see langword="true"/> if the file was loaded; otherwise <see langword="false"/>.</returns>
    Task<bool> LoadRewardPortraits();

    /// <summary>
    /// Checks if the texture sheet image is in the reward portraits data file. An error is displayed if it is not.
    /// </summary>
    /// <returns><see langword="true"/> if the texture sheet image is in the file; otherwise <see langword="false"/>.</returns>
    bool HasTextureSheetImage();

    /// <summary>
    /// Extracts the portraits of a texture sheet.
    /// </summary>
    /// <returns><see langword="true"/> if any portrait was extracted; otherwise <see langword="false"/>.</returns>
    Task<bool> Extract();

    /// <summary>
    /// Displays the portraits of the texture sheet image.
    /// </summary>
    void DisplayAvailablePortraits();
}
