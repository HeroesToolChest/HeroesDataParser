namespace HeroesDataParser.Core;

public interface ICDNCacheDeleteService
{
    /// <summary>
    /// Deletes the cdn-cache directory and all of its files.
    /// </summary>
    /// <returns><see langword="true"/> if the directory was deleted or does not exist; <see langword="false"/> if it could not be fully deleted.</returns>
    bool Delete();
}
