namespace HeroesDataParser.Core;

public interface ICDNCacheInfoService
{
    /// <summary>
    /// Displays the number of files in the cdn-cache directory and their total size.
    /// </summary>
    /// <returns><see langword="true"/> if the size was displayed or the directory does not exist; <see langword="false"/> if the directory could not be read.</returns>
    bool DisplayInfo();
}
