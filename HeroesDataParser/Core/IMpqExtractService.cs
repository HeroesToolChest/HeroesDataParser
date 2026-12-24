namespace HeroesDataParser.Core;

public interface IMpqExtractService
{
    /// <summary>
    /// Extracts all the files of the MPQ file.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the extraction.</param>
    /// <returns><see langword="true"/> if the extraction ran to the end and no file failed; <see langword="false"/> if the MPQ file could not be opened, a file failed to extract, or it was cancelled.</returns>
    Task<bool> Extract(CancellationToken cancellationToken = default);
}
