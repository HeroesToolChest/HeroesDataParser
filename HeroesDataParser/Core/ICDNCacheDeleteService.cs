namespace HeroesDataParser.Core;

public interface ICDNCacheDeleteService
{
    /// <summary>
    /// Deletes the cdn-cache directory and all of its files, after asking for confirmation unless it is skipped by the options.
    /// </summary>
    /// <param name="cancellationToken">A token to cancel the confirmation.</param>
    /// <returns><see langword="true"/> if the directory was deleted or does not exist; <see langword="false"/> if it was not confirmed or could not be fully deleted.</returns>
    Task<bool> Delete(CancellationToken cancellationToken = default);
}
