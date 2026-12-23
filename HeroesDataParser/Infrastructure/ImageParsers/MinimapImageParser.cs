namespace HeroesDataParser.Infrastructure.ImageParsers;

public class MinimapImageParser : ImageParserBase<Map>
{
    public MinimapImageParser(ILogger<MinimapImageParser> logger, IHeroesStormLoaderService heroesStormLoaderService)
        : base(logger, heroesStormLoaderService)
    {
    }

    public override ExtractImageOptions ExtractImageOption => ExtractImageOptions.Minimap;

    protected override string Subdirectory => "minimaps";

    protected override void SetImages(Map element)
    {
        ProcessMinimapImage(element.CustomMinimapImage, element.CustomMinimapImagePath, element.Id);
        ProcessMinimapImage(element.MinimapHoverImage, element.MinimapHoverImagePath, element.Id);
    }

    private void ProcessMinimapImage(string? imageName, ImagePath? imagePath, string elementId)
    {
        if (!string.IsNullOrWhiteSpace(imageName) && !string.IsNullOrWhiteSpace(imagePath?.FilePath))
        {
            AddToFiles(imageName, elementId, async (directoryPath) =>
            {
                await ProcessStaticImage(imageName, imagePath, directoryPath);
            });
        }
    }
}
