namespace HeroesDataParser.Core;

public interface IJsonCreateService
{
    /// <summary>
    /// Creates a JSON patch file from the differences of two JSON files.
    /// </summary>
    /// <returns><see langword="true"/> if the patch file was created or there are no differences; otherwise <see langword="false"/>.</returns>
    Task<bool> CreateJsonPatch();
}
