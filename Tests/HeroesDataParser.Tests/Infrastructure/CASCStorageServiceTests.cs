using Heroes.StormData.CASC;
using HeroesDataParser.Infrastructure;
using Spectre.Console;

namespace HeroesDataParser.Tests.Infrastructure;

[TestClass]
public class CASCStorageServiceTests
{
    [TestMethod]
    public void CDNCacheOptions_Defaults_AreSet()
    {
        // act
        CDNCacheOptions options = new();

        // assert
        options.Enabled.Should().BeTrue();
        options.MaxSizeMB.Should().Be(1024);
        options.MaxUnusedDays.Should().Be(30);
        options.MaxSizeBytes.Should().Be(1024L * 1024 * 1024);
        options.MaxUnusedAge.Should().Be(TimeSpan.FromDays(30));
    }

    [TestMethod]
    [DataRow(0)]
    [DataRow(-1)]
    public void CDNCacheOptions_ZeroOrLess_IsNoLimit(int value)
    {
        // act
        CDNCacheOptions options = new()
        {
            MaxSizeMB = value,
            MaxUnusedDays = value,
        };

        // assert
        options.MaxSizeBytes.Should().BeNull();
        options.MaxUnusedAge.Should().BeNull();
    }

    [TestMethod]
    public void GetCASCConfig_CDNCacheOptions_SetsCacheLimits()
    {
        // arrange
        CASCStorageService cascStorageService = CreateCASCStorageService(new CDNCacheOptions()
        {
            MaxSizeMB = 512,
            MaxUnusedDays = 7,
        });

        // act
        CASCStorageConfig cascConfig = cascStorageService.GetCASCConfig(new StorageLoadOptions() { Type = StorageType.Online });

        // assert
        cascConfig.CacheMaxSize.Should().Be(512L * 1024 * 1024);
        cascConfig.CacheMaxUnusedAge.Should().Be(TimeSpan.FromDays(7));
    }

    [TestMethod]
    public void GetCASCConfig_CDNCacheOptionsWithNoLimits_SetsNoCacheLimits()
    {
        // arrange
        CASCStorageService cascStorageService = CreateCASCStorageService(new CDNCacheOptions()
        {
            MaxSizeMB = 0,
            MaxUnusedDays = 0,
        });

        // act
        CASCStorageConfig cascConfig = cascStorageService.GetCASCConfig(new StorageLoadOptions() { Type = StorageType.Online });

        // assert
        cascConfig.CacheMaxSize.Should().BeNull();
        cascConfig.CacheMaxUnusedAge.Should().BeNull();
    }

    [TestMethod]
    public void GetCASCConfig_CDNCacheDisabled_SetsNoCacheDirectory()
    {
        // arrange
        CASCStorageService cascStorageService = CreateCASCStorageService(new CDNCacheOptions()
        {
            Enabled = false,
        });

        // act
        CASCStorageConfig cascConfig = cascStorageService.GetCASCConfig(new StorageLoadOptions() { Type = StorageType.Online });

        // assert
        cascConfig.CacheDirectory.Should().BeNull();
    }

    [TestMethod]
    public void GetCASCConfig_CDNCacheEnabled_SetsCacheDirectory()
    {
        // arrange
        CASCStorageService cascStorageService = CreateCASCStorageService(new CDNCacheOptions());

        // act
        CASCStorageConfig cascConfig = cascStorageService.GetCASCConfig(new StorageLoadOptions() { Type = StorageType.Online });

        // assert
        cascConfig.CacheDirectory.Should().EndWith(Constants.CDNCacheDirectory);
    }

    private static CASCStorageService CreateCASCStorageService(CDNCacheOptions cdnCacheOptions)
    {
        IOptions<CDNCacheOptions> options = Substitute.For<IOptions<CDNCacheOptions>>();
        options.Value.Returns(cdnCacheOptions);

        return new CASCStorageService(
            Substitute.For<ILogger<CASCStorageService>>(),
            Substitute.For<ILoggerFactory>(),
            Substitute.For<IAnsiConsole>(),
            Substitute.For<IHttpClientFactory>(),
            options);
    }
}
