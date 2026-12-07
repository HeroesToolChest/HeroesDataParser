namespace HeroesDataParser.Infrastructure.ImageParsers.Tests;

[TestClass]
public class UnitAbilityTalentImageParserTests : ImageWriterBase
{
    private readonly ILogger<UnitAbilityTalentImageParser> _logger;
    private readonly IHeroesStormLoaderService _heroesStormLoaderService;

    private readonly HeroesLoader _heroesStormLoader;

    public UnitAbilityTalentImageParserTests()
    {
        _logger = Substitute.For<ILogger<UnitAbilityTalentImageParser>>();
        _heroesStormLoaderService = Substitute.For<IHeroesStormLoaderService>();

        _heroesStormLoader = TestHeroesStormLoader.GetArrangedHeroesStormLoader();
        _heroesStormLoaderService.HeroesLoader.Returns(_heroesStormLoader);
    }

    [TestMethod]
    public void GetImages_HasImages_GetImagePaths()
    {
        // arrange
        UnitAbilityTalentImageParser unitAbilityTalentImageParser = new(_logger, _heroesStormLoaderService);

        SortedDictionary<string, Unit> elementsById = [];

        Unit unit = new("id1");

        Ability ability1 = new()
        {
            Icon = "ability1.png",
            IconPath = new ImagePath { FilePath = Path.Join(TestImagesDirectory, "ability_icon1.dds") },
        };
        unit.AddAbility(ability1);

        unit.AddAbility(new Ability()
        {
            Icon = "ability2.png",
            IconPath = new ImagePath { FilePath = Path.Join(TestImagesDirectory, "ability_icon2.dds") },
        });

        unit.AssignSubAbilityToLink(
            new Ability()
            {
                Icon = "subAbility1.png",
                IconPath = new ImagePath { FilePath = Path.Join(TestImagesDirectory, "subAbility_icon1.dds") },
            },
            ability1.LinkId);

        unit.AssignSubAbilityToLink(
            new Ability()
            {
                Icon = "subAbility2.png",
                IconPath = new ImagePath { FilePath = Path.Join(TestImagesDirectory, "subAbility_icon2.dds") },
            },
            ability1.LinkId);

        elementsById.Add("unit1", unit);

        // act
        HashSet<ImageWriterFile> imageWriterFiles = unitAbilityTalentImageParser.GetImages(elementsById);

        // assert
        imageWriterFiles.Should().HaveCount(4);

        List<ImageWriterFile> imageWriterFileList = [.. imageWriterFiles];

        ImageWriterFile abilityPath1 = imageWriterFileList[0];
        abilityPath1.ElementId.Should().Be("id1");
        abilityPath1.FileName.Should().Be("ability1.png");
        abilityPath1.SubDirectoryPath.Should().Be("abilitytalents");

        ImageWriterFile abilityPath2 = imageWriterFileList[1];
        abilityPath2.ElementId.Should().Be("id1");
        abilityPath2.FileName.Should().Be("ability2.png");
        abilityPath2.SubDirectoryPath.Should().Be("abilitytalents");

        ImageWriterFile subAbilityPath1 = imageWriterFileList[2];
        subAbilityPath1.ElementId.Should().Be("id1");
        subAbilityPath1.FileName.Should().Be("subAbility1.png");
        subAbilityPath1.SubDirectoryPath.Should().Be("abilitytalents");

        ImageWriterFile subAbilityPath2 = imageWriterFileList[3];
        subAbilityPath2.ElementId.Should().Be("id1");
        subAbilityPath2.FileName.Should().Be("subAbility2.png");
        subAbilityPath2.SubDirectoryPath.Should().Be("abilitytalents");
    }

    [TestMethod]
    public async Task ProcessImageFile_FileExists_ImagesAreCreated()
    {
        // arrange
        string outputImageDirectory = Path.Combine(OutputBaseDirectory, OutputImageDirectory, nameof(Unit));
        Directory.CreateDirectory(outputImageDirectory);

        SortedDictionary<string, Unit> elementsById = [];

        Unit unit = new("id1");

        Ability ability = new()
        {
            Icon = "storm_temp_war3_btnskeletonarcher.png",
            IconPath = new ImagePath { FilePath = Path.Join(TestImagesDirectory, "storm_temp_war3_btnskeletonarcher.dds") },
        };

        unit.AddAbility(ability);

        unit.AssignSubAbilityToLink(
            new Ability()
            {
                Icon = "storm_temp_war3_btnskeletonwarrior.png",
                IconPath = new ImagePath { FilePath = Path.Join(TestImagesDirectory, "storm_temp_war3_btnskeletonwarrior.dds") },
            },
            ability.LinkId);

        elementsById.Add("unit1", unit);

        UnitAbilityTalentImageParser unitAbilityTalentImageParser = new(_logger, _heroesStormLoaderService);
        HashSet<ImageWriterFile> imageWriterFiles = unitAbilityTalentImageParser.GetImages(elementsById);

        // act
        foreach (ImageWriterFile imageWriterFile in imageWriterFiles)
            await imageWriterFile.ProcessImageFile.Invoke(outputImageDirectory);

        // assert
        File.Exists(Path.Combine(outputImageDirectory, "storm_temp_war3_btnskeletonarcher.png")).Should().BeTrue();
        File.Exists(Path.Combine(outputImageDirectory, "storm_temp_war3_btnskeletonwarrior.png")).Should().BeTrue();
    }
}