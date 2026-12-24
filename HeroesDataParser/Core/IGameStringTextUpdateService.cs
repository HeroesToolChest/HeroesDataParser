namespace HeroesDataParser.Core;

public interface IGameStringTextUpdateService
{
    /// <summary>
    /// Formats the gamestring text of a data or gamestrings file.
    /// </summary>
    /// <returns><see langword="true"/> if the file was formatted or has no gamestrings to format; <see langword="false"/> if the file is not valid.</returns>
    Task<bool> FormatGameStringText();
}
