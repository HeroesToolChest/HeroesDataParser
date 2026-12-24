namespace HeroesDataParser.Core;

public interface IPortraitExtractAutoService
{
    /// <summary>
    /// Extracts the portraits of all the texture sheets that are found in the Battle.net cache.
    /// </summary>
    /// <returns><see langword="true"/> if any portrait was extracted; otherwise <see langword="false"/>. A texture sheet that is not in the cache is not a failure by itself.</returns>
    Task<bool> Extract();
}
