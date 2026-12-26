using Heroes.Element;

namespace HeroesDataParser.Infrastructure.Commands.PortraitCommands;

public class PortraitInfoService : PortraitBase, IPortraitInfoService
{
    private readonly PortraitInfoOptions _options;

    public PortraitInfoService(ILogger<PortraitInfoService> logger, IOptions<PortraitInfoOptions> options, IAnsiConsole console)
        : base(logger, console)
    {
        _options = options.Value;
    }

    public async Task<bool> DisplayInfo()
    {
        using JsonDocument? jsonDocument = await ItemsJsonFile.LoadData(_options.RewardPortraitDataFilePath, DataType.RewardPortraitData, Logger, Console);
        if (jsonDocument is null)
            return false;

        using RewardPortraitDataDocument rewardPortraitDataDocument = RewardPortraitDataDocument.Load(jsonDocument);

        List<RewardPortrait> rewardPortraits = [.. rewardPortraitDataDocument.GetElements()];

        if (_options.ShowTextureSheetsFileNames)
            DisplayTextureSheetImageFileNames(rewardPortraits);

        bool hasTextureSheetImageName = !string.IsNullOrWhiteSpace(_options.TextureSheetImageName);

        // both of these display the names of the portraits
        if (_options.ShowIconSlotFileNames.HasValue || hasTextureSheetImageName)
            LocalizedTextWarning(rewardPortraitDataDocument);

        if (_options.ShowIconSlotFileNames.HasValue)
            DisplayFileNamesWithIconSlot(rewardPortraits);

        if (hasTextureSheetImageName)
            DisplayPortraitsFromTextureSheetImage(rewardPortraits, _options.TextureSheetImageName!);

        return true;
    }

    private static List<RewardPortrait> GetRewardPortraitWithImage(List<RewardPortrait> rewardPortraits)
    {
        return [
            .. rewardPortraits
            .Where(x => !string.IsNullOrWhiteSpace(x.TextureSheet.Image))
            .DistinctBy(x => x.TextureSheet.Image)
            .OrderBy(x => x.TextureSheet.Image),
        ];
    }

    private void DisplayTextureSheetImageFileNames(List<RewardPortrait> rewardPortraits)
    {
        List<RewardPortrait> rewardPortraitWithImage = GetRewardPortraitWithImage(rewardPortraits);

        if (rewardPortraitWithImage.Count > 0)
            Console.WriteLine($"There are {rewardPortraitWithImage.Count} texture sheet image file names in the reward portrait data json file");
        else
            Console.MarkupLineInterpolated($"[yellow]There are {rewardPortraitWithImage.Count} texture sheet image files in the reward portrait data json file[/]");

        Logger.LogInformation("{Count} texture sheet image files in the reward portrait data json file", rewardPortraitWithImage.Count);

        if (rewardPortraitWithImage.Count < 1)
            return;

        foreach (RewardPortrait item in rewardPortraitWithImage)
        {
            Console.WriteLine(item.TextureSheet.Image!);
        }

        Console.WriteLine();
    }

    private void DisplayFileNamesWithIconSlot(List<RewardPortrait> rewardPortraits)
    {
        List<RewardPortrait> rewardPortraitWithImages = GetRewardPortraitWithImage(rewardPortraits);
        List<RewardPortrait> rewardPortraitsWithIconSlot = [
            .. rewardPortraits
            .Where(x => x.IconSlot == _options.ShowIconSlotFileNames && !string.IsNullOrWhiteSpace(x.TextureSheet.Image))
            .OrderBy(x => x.Name?.RawText)
            .ThenBy(x => x.Id),
        ];

        if (rewardPortraitsWithIconSlot.Count < rewardPortraitWithImages.Count)
        {
            List<RewardPortrait> diffRewardPortraits = [.. rewardPortraitWithImages.Where(x => !rewardPortraitsWithIconSlot.Any(y => y.TextureSheet.Image == x.TextureSheet.Image))];

            Console.MarkupLineInterpolated($"[yellow]There are {diffRewardPortraits.Count} texture sheet image file names that do not have the icon slot {_options.ShowIconSlotFileNames}[/]");

            foreach (RewardPortrait item in diffRewardPortraits)
            {
                Logger.LogDebug("Missing icon slot - Image File Name: {ImageFileName}", item.TextureSheet.Image);

                Console.WriteLine(item.TextureSheet.Image!);
            }

            Console.WriteLine();
        }

        if (rewardPortraitsWithIconSlot.Count > 0)
        {
            Console.WriteLine($"All the {rewardPortraitsWithIconSlot.Count} texture sheet image file names that have icon slot {_options.ShowIconSlotFileNames}:");
        }
        else
        {
            Console.MarkupLineInterpolated($"[yellow]There are no texture sheet image file names that have icon slot {_options.ShowIconSlotFileNames}[/]");
            return;
        }

        Table tableWithSlots = new();
        tableWithSlots.AddColumn("Name");
        tableWithSlots.AddColumn("Id");
        tableWithSlots.AddColumn("Texture Sheet");

        foreach (RewardPortrait item in rewardPortraitsWithIconSlot)
        {
            Logger.LogDebug("Id: {Id}, Image File Name: {ImageFileName}", item.Id, item.TextureSheet.Image);

            tableWithSlots.AddRow(item.Name?.RawText ?? string.Empty, item.Id, item.TextureSheet.Image!);
        }

        Console.Write(tableWithSlots);
        Console.WriteLine();
    }

    private void LocalizedTextWarning(RewardPortraitDataDocument rewardPortraitDataDocument)
    {
        if (rewardPortraitDataDocument.Meta.LocalizedText == LocalizedText.Extracted)
        {
            Logger.LogWarning("Localized text is set to 'Extract'");
            Console.MarkupLineInterpolated($"[yellow]Localized text is set to 'Extract', the names of the portraits are not in the file.[/]");
        }
    }
}
