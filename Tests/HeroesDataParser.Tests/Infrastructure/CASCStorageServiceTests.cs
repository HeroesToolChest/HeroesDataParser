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
    [DataRow(8796093022208, 10675200)] // the smallest values that are too large
    [DataRow(17592186044416, int.MaxValue)] // the size in bytes would overflow to 0
    [DataRow(long.MaxValue, int.MaxValue)]
    public void CDNCacheOptions_TooLargeToConvert_IsNoLimit(long maxSizeMB, int maxUnusedDays)
    {
        // arrange
        CDNCacheOptions options = new()
        {
            MaxSizeMB = maxSizeMB,
            MaxUnusedDays = maxUnusedDays,
        };

        // act & assert
        options.MaxSizeBytes.Should().BeNull();
        options.MaxUnusedAge.Should().BeNull();
    }

    [TestMethod]
    public void CDNCacheOptions_LargestLimits_AreConverted()
    {
        // arrange
        CDNCacheOptions options = new()
        {
            MaxSizeMB = 8796093022207,
            MaxUnusedDays = 10675199,
        };

        // act & assert
        options.MaxSizeBytes.Should().Be(9223372036853727232);
        options.MaxUnusedAge.Should().Be(TimeSpan.FromDays(10675199));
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

    [TestMethod]
    [DataRow(false)]
    [DataRow(true)]
    public void GetCASCConfig_GameStorage_SetsDownloadMissingLocalFiles(bool downloadMissing)
    {
        // arrange
        CASCStorageService cascStorageService = CreateCASCStorageService(new CDNCacheOptions());

        // act
        CASCStorageConfig cascConfig = cascStorageService.GetCASCConfig(new StorageLoadOptions()
        {
            Type = StorageType.Game,
            Path = TestConstants.TestDirectory,
            DownloadMissing = downloadMissing,
        });

        // assert
        cascConfig.DownloadMissingLocalFiles.Should().Be(downloadMissing);
    }

    [TestMethod]
    public void GetCASCConfig_GameStorageByDefault_DoesNotDownloadMissingLocalFiles()
    {
        // arrange
        CASCStorageService cascStorageService = CreateCASCStorageService(new CDNCacheOptions());

        // act
        CASCStorageConfig cascConfig = cascStorageService.GetCASCConfig(new StorageLoadOptions() { Type = StorageType.Game, Path = TestConstants.TestDirectory });

        // assert
        cascConfig.DownloadMissingLocalFiles.Should().BeFalse();
    }

    [TestMethod]
    [DataRow("herot", "2.57.1.98674_ptr")]
    [DataRow("hero", "2.57.1.98674")]
    public async Task GetVersion_LocalInstallation_IsPtrFromTheBuildConfig(string buildProduct, string expectedVersion)
    {
        // arrange
        string heroesDirectory = Path.Combine(TestConstants.TestDirectory, nameof(GetVersion_LocalInstallation_IsPtrFromTheBuildConfig), buildProduct);
        CreateInstallation(heroesDirectory, $"# Build Configuration\n\nbuild-name = B98674\nbuild-uid = {buildProduct}\nbuild-product = Hero\n");

        CASCStorageService cascStorageService = CreateCASCStorageService(new CDNCacheOptions());
        CASCStorageConfig cascConfig = cascStorageService.GetCASCConfig(new StorageLoadOptions() { Type = StorageType.Game, Path = heroesDirectory });

        // act
        HeroesDataVersion? version = await cascStorageService.GetVersion(cascConfig);

        // assert
        version.Should().NotBeNull();
        version.GetAsVersionString().Should().Be(expectedVersion);
    }

    [TestMethod]
    [DataRow(null)]
    [DataRow("build-name = B98674\n")]
    public async Task GetVersion_LocalInstallationWithNoBuildProduct_IsNotPtr(string? buildConfig)
    {
        // arrange
        string heroesDirectory = Path.Combine(TestConstants.TestDirectory, nameof(GetVersion_LocalInstallationWithNoBuildProduct_IsNotPtr), buildConfig is null ? "nofile" : "novalue");
        CreateInstallation(heroesDirectory, buildConfig);

        CASCStorageService cascStorageService = CreateCASCStorageService(new CDNCacheOptions());
        CASCStorageConfig cascConfig = cascStorageService.GetCASCConfig(new StorageLoadOptions() { Type = StorageType.Game, Path = heroesDirectory });

        // act
        HeroesDataVersion? version = await cascStorageService.GetVersion(cascConfig);

        // assert
        version.Should().NotBeNull();
        version.GetAsVersionString().Should().Be("2.57.1.98674");
    }

    // only the files that the version is read from
    private static void CreateInstallation(string heroesDirectory, string? buildConfig)
    {
        const string buildKey = "49725ebf2ce1dbfda65efa1d41bcea50";

        Directory.CreateDirectory(heroesDirectory);
        File.WriteAllText(
            Path.Combine(heroesDirectory, ".build.info"),
            $"Branch!STRING:0|Active!DEC:1|Build Key!HEX:16|Version!STRING:0|Product!STRING:0\nus|1|{buildKey}|2.57.1.98674|\n");

        if (buildConfig is null)
            return;

        string buildConfigDirectory = Path.Combine(heroesDirectory, "HeroesData", "config", buildKey[..2], buildKey[2..4]);

        Directory.CreateDirectory(buildConfigDirectory);
        File.WriteAllText(Path.Combine(buildConfigDirectory, buildKey), buildConfig);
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
