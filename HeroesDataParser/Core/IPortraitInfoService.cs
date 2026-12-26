namespace HeroesDataParser.Core;

public interface IPortraitInfoService
{
    /// <summary>
    /// Displays the selected information about a reward portraits data file.
    /// </summary>
    /// <returns><see langword="true"/> if the file could be read, otherwise <see langword="false"/>.</returns>
    Task<bool> DisplayInfo();
}
