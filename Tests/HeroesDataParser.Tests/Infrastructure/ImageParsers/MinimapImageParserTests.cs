namespace HeroesDataParser.Infrastructure.ImageParsers.Tests;

[TestClass]
public class MinimapImageParserTests : ImageWriterBase
{
    private readonly ILogger<MinimapImageParser> _logger;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;

    private readonly HeroesLoader _heroesStormLoader;

    public MinimapImageParserTests()
    {
        _logger = Substitute.For<ILogger<MinimapImageParser>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();

        _heroesStormLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(_heroesStormLoader);
    }

    [TestMethod]
    public void GetImages_HasImages_GetImagePaths()
    {
        // arrange
        MinimapImageParser minimapImageParser = new(_logger, _heroesStormLoaderService);

        SortedDictionary<string, Map> elementsById = [];
        elementsById.Add("map1", new Map("id1")
        {
            CustomMinimapImage = "minimap1.png",
            CustomMinimapImagePath = new ImagePath { FilePath = Path.Join(TestImagesDirectory, "minimap1.dds") },
            MinimapHoverImage = "minimap1_hover.png",
            MinimapHoverImagePath = new ImagePath { FilePath = Path.Join(TestImagesDirectory, "minimap1_hover.dds") },
        });
        elementsById.Add("map2", new Map("id2")
        {
            MinimapHoverImage = "minimap2_hover.png",
            MinimapHoverImagePath = new ImagePath { FilePath = Path.Join(TestImagesDirectory, "minimap2_hover.dds") },
        });
        elementsById.Add("map3", new Map("id3"));

        // act
        HashSet<ImageWriterFile> imageWriterFiles = minimapImageParser.GetImages(elementsById);

        // assert
        imageWriterFiles.Select(x => (x.ElementId, x.FileName, x.SubDirectoryPath)).Should().Equal(
            ("id1", "minimap1.png", "minimaps"),
            ("id1", "minimap1_hover.png", "minimaps"),
            ("id2", "minimap2_hover.png", "minimaps"));
    }

    [TestMethod]
    public async Task ProcessImageFile_FilesExistInMpq_ImagesAreCreated()
    {
        // arrange
        string outputImageDirectory = Path.Combine(OutputBaseDirectory, OutputImageDirectory, nameof(MinimapImageParserTests));
        Directory.CreateDirectory(outputImageDirectory);

        SortedDictionary<string, Map> elementsById = [];
        elementsById.Add("map1", new Map("id1")
        {
            CustomMinimapImage = "minimap_from_dds.png",
            CustomMinimapImagePath = new ImagePath { FilePath = "TestS2MAFiles/minimaps.s2ma", MpqEntryPath = @"base.stormdata\stormdata_minimap.dds" },
            MinimapHoverImage = "minimap_from_tga.png",
            MinimapHoverImagePath = new ImagePath { FilePath = "TestS2MAFiles/minimaps.s2ma", MpqEntryPath = "other_minimap_hover.tga" },
        });

        MinimapImageParser minimapImageParser = new(_logger, _heroesStormLoaderService);
        HashSet<ImageWriterFile> imageWriterFiles = minimapImageParser.GetImages(elementsById);

        // act
        foreach (ImageWriterFile imageWriterFile in imageWriterFiles)
            await imageWriterFile.ProcessImageFile.Invoke(outputImageDirectory);

        // assert
        File.Exists(Path.Combine(outputImageDirectory, "minimap_from_dds.png")).Should().BeTrue();
        File.Exists(Path.Combine(outputImageDirectory, "minimap_from_tga.png")).Should().BeTrue();
    }
}
