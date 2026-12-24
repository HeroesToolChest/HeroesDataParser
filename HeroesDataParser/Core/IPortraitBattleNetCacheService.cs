namespace HeroesDataParser.Core;

public interface IPortraitBattleNetCacheService
{
    /// <summary>
    /// Copies the .wafl files of the Battle.net cache as image files.
    /// </summary>
    /// <returns><see langword="true"/> if all the files were copied or there are none; <see langword="false"/> if any was not copied.</returns>
    bool CopyWaflFiles();
}
