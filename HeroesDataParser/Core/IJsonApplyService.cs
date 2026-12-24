namespace HeroesDataParser.Core;

public interface IJsonApplyService
{
    /// <summary>
    /// Applies a JSON patch file to a data or gamestrings file.
    /// </summary>
    /// <returns><see langword="true"/> if the patched file was created (and the patch file deleted, if selected); otherwise <see langword="false"/>.</returns>
    Task<bool> ApplyJsonPatch();
}
