namespace HeroesDataParser.Core;

public interface ICASCStorageService
{
    /// <summary>
    /// Gets the <see cref="CASCStorageConfig"/> of the CASC storage (local or online) described by <paramref name="storageLoadOptions"/>.
    /// </summary>
    /// <param name="storageLoadOptions">The storage options. Must be <see cref="StorageType.Game"/> or <see cref="StorageType.Online"/>.</param>
    /// <returns>The <see cref="CASCStorageConfig"/>.</returns>
    CASCStorageConfig GetCASCConfig(StorageLoadOptions storageLoadOptions);

    /// <summary>
    /// Gets the version of the build that the storage would be opened with, without opening it.
    /// </summary>
    /// <param name="cascConfig">The <see cref="CASCStorageConfig"/>.</param>
    /// <param name="cancellationToken">A token to cancel the download.</param>
    /// <returns>The <see cref="HeroesDataVersion"/> or <see langword="null"/> if it is unknown.</returns>
    Task<HeroesDataVersion?> GetVersion(CASCStorageConfig cascConfig, CancellationToken cancellationToken = default);

    /// <summary>
    /// Opens the CASC storage, showing the progress in the console.
    /// </summary>
    /// <param name="cascConfig">The <see cref="CASCStorageConfig"/>.</param>
    /// <param name="cancellationToken">A token to cancel opening the storage.</param>
    /// <returns>The opened <see cref="CASCStorage"/>. The caller owns it and must dispose of it.</returns>
    Task<CASCStorage> Open(CASCStorageConfig cascConfig, CancellationToken cancellationToken = default);
}
