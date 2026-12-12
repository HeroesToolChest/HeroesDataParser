namespace HeroesDataParser.Core;

public interface ICASCExtractService
{
    /// <summary>
    /// Extracts the files of the mods directory of the CASC storage that match the include and exclude filters.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the extraction.</param>
    /// <returns><see langword="true"/> if the extraction ran to the end and no file failed; <see langword="false"/> if it could not start, a file failed to extract, or it was cancelled.</returns>
    Task<bool> RootDirectoryExtract(CancellationToken cancellationToken = default);
}
