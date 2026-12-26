using Heroes.Element;

namespace HeroesDataParser.Infrastructure.Commands.PortraitCommands;

public class PortraitExtractService : PortraitExtractBase, IPortraitExtractService
{
    private readonly PortraitExtractOptions _options;

    private List<RewardPortrait> _rewardPortraits = [];

    public PortraitExtractService(ILogger<PortraitExtractService> logger, IOptions<PortraitExtractOptions> options, IAnsiConsole console)
        : base(logger, console)
    {
        _options = options.Value;
    }

    public async Task<bool> LoadRewardPortraits()
    {
        using JsonDocument? jsonDocument = await ItemsJsonFile.LoadData(_options.RewardPortraitDataFilePath, DataType.RewardPortraitData, Logger, Console);
        if (jsonDocument is null)
            return false;

        using RewardPortraitDataDocument rewardPortraitDataDocument = RewardPortraitDataDocument.Load(jsonDocument);

        _rewardPortraits = [.. rewardPortraitDataDocument.GetElements()];

        return true;
    }

    public bool HasTextureSheetImage()
    {
        if (_rewardPortraits.Any(x => _options.RewardPortraitTextureSheetImage.Equals(x.TextureSheet.Image, StringComparison.Ordinal)))
            return true;

        Logger.LogError("The texture sheet image '{TextureSheetImage}' is not in the data file {FilePath}", _options.RewardPortraitTextureSheetImage, _options.RewardPortraitDataFilePath);
        Console.MarkupLineInterpolated($"[red]The texture sheet image '{_options.RewardPortraitTextureSheetImage}' is not in the data file[/]");
        Console.MarkupLine("[red]Use the portrait info command with the --texture-sheets option to display all of them[/]");

        return false;
    }

    public async Task<bool> Extract()
    {
        OutputDirectory = _options.OutputDirectory;

        (_, int extractedCount) = await ExtractImageFiles(_rewardPortraits, _options.CacheTextureSheetImageFilePath, _options.RewardPortraitTextureSheetImage, _options.DeleteTextureSheet);

        return extractedCount > 0;
    }

    public void DisplayAvailablePortraits()
    {
        DisplayPortraitsFromTextureSheetImage(_rewardPortraits, _options.RewardPortraitTextureSheetImage);
    }
}
