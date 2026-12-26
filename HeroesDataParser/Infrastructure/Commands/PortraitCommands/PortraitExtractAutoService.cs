using System.Xml;

namespace HeroesDataParser.Infrastructure.Commands.PortraitCommands;

public class PortraitExtractAutoService : PortraitExtractBase, IPortraitExtractAutoService
{
    private readonly PortraitExtractAutoOptions _options;

    public PortraitExtractAutoService(ILogger<PortraitExtractAutoService> logger, IOptions<PortraitExtractAutoOptions> options, IAnsiConsole console)
        : base(logger, console)
    {
        _options = options.Value;
    }

    public async Task<bool> Extract()
    {
        OutputDirectory = _options.OutputDirectory;

        Dictionary<string, PortraitExtract>? portraitsByTextureSheetImageXml = LoadPortraitDataFromXml();
        if (portraitsByTextureSheetImageXml is null)
            return false;

        if (portraitsByTextureSheetImageXml.Count < 1)
        {
            Logger.LogWarning("No texture sheets were found to auto-extract in the XML configuration.");
            Console.MarkupLine("[yellow]No texture sheets were found to auto-extract in the XML configuration[/]");

            return false;
        }

        List<RewardPortrait>? rewardPortraits = await GetRewardPortraits(_options.RewardPortraitDataFilePath);
        if (rewardPortraits is null)
            return false;

        int textureSheetFoundCount = 0;
        int autoExtractUpToDateCount = 0;
        int totalExtractedCount = 0;

        List<KeyValuePair<string, PortraitExtract>> notFoundFileFromXml = [];

        HashSet<string> textureSheetImageData = rewardPortraits
            .Select(x => x.TextureSheet.Image)
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .ToHashSet()!;

        Console.WriteLine($"There are {portraitsByTextureSheetImageXml.Count} texture sheets to be found in the cache for auto-extraction");
        Console.WriteLine($"There are {textureSheetImageData.Count} texture sheets found in the reward data json file");

        foreach (KeyValuePair<string, PortraitExtract> item in portraitsByTextureSheetImageXml)
        {
            Logger.LogDebug("Attempting to extract '{OriginalFileName}' as '{TextureSheetImage}'", item.Value.OriginalFileName, item.Value.TextureSheetImage);

            Console.WriteLine();
            Console.WriteLine($"Attempting to extract '{item.Value.OriginalFileName}' as '{item.Value.TextureSheetImage}'");

            string[] files = Directory.GetFiles(_options.BattleNetCacheDirectory, $"{item.Value.OriginalFileName}.*", SearchOption.AllDirectories);
            if (files.Length < 1)
            {
                Logger.LogWarning("Could not find the file '{FilePath}' in the cache directory.", Path.Combine(_options.BattleNetCacheDirectory, item.Value.OriginalFileName));
                Console.MarkupLineInterpolated($"[yellow]Could not find the file '{Path.Combine(_options.BattleNetCacheDirectory, item.Value.OriginalFileName)}'[/]");

                notFoundFileFromXml.Add(item);

                continue;
            }

            (bool isUpToDate, int extractedCount) = await ExtractImageFiles(rewardPortraits, files[0], item.Value.TextureSheetImage, _options.DeleteTextureSheet);

            if (isUpToDate)
                autoExtractUpToDateCount++;

            totalExtractedCount += extractedCount;

            textureSheetFoundCount++;
        }

        Console.WriteLine();

        if (textureSheetFoundCount == portraitsByTextureSheetImageXml.Count)
            Console.MarkupLineInterpolated($"[green]{textureSheetFoundCount} out of {portraitsByTextureSheetImageXml.Count} texture sheets were found in the cache[/]");
        else
            Console.MarkupLineInterpolated($"[yellow]Only {textureSheetFoundCount} out of {portraitsByTextureSheetImageXml.Count} texture sheets were found in the cache[/]");

        if (notFoundFileFromXml.Count > 0)
        {
            Console.MarkupLine("[yellow]The following were not found:[/]");

            Table table = new();
            table.AddColumn("Image");
            table.AddColumn("Zero Slot Portrait Id");
            table.AddColumn("One Slot Portrait Id");
            table.AddColumn("File (not found)");

            foreach (KeyValuePair<string, PortraitExtract> item in notFoundFileFromXml)
            {
                Logger.LogWarning("Not found in cache: '{TextureSheetImage}' '{IconSlotZeroRewardPortraitId}' '{IconSlotOneRewardPortraitId}' '{OriginalFileName}'", item.Value.TextureSheetImage, item.Value.IconSlotZeroRewardPortraitId, item.Value.IconSlotOneRewardPortraitId, item.Value.OriginalFileName);

                table.AddRow(item.Value.TextureSheetImage, item.Value.IconSlotZeroRewardPortraitId, item.Value.IconSlotOneRewardPortraitId, item.Value.OriginalFileName);
            }

            Console.Write(table);
        }

        Console.WriteLine();

        List<string> notInXml = [.. textureSheetImageData.Except(portraitsByTextureSheetImageXml.Keys)];

        if (notInXml.Count > 0)
        {
            Console.MarkupLineInterpolated($"[yellow]The following {notInXml.Count} texture sheet(s) are in the reward data json file and not in the auto-extraction xml file (need to be added)[/]");

            foreach (string item in notInXml)
            {
                Console.WriteLine(item);
            }
        }
        else if (!notFoundFileFromXml.Any(x => textureSheetImageData.Contains(x.Key)))
        {
            Console.MarkupLine("[green]All texture sheets in the reward data json file were found in the cache[/]");
        }

        Console.WriteLine();

        // nothing to be up to date if none were found
        if (textureSheetFoundCount > 0)
        {
            if (autoExtractUpToDateCount == textureSheetFoundCount)
                Console.MarkupLineInterpolated($"[green]{autoExtractUpToDateCount} out of {textureSheetFoundCount} texture sheets in the auto-extract xml file were up to date[/]");
            else
                Console.MarkupLineInterpolated($"[yellow]Only {autoExtractUpToDateCount} out of {textureSheetFoundCount} texture sheets in the auto-extract xml file were up to date[/]");
        }

        return totalExtractedCount > 0;
    }

    // returns null if the file is not valid XML
    private Dictionary<string, PortraitExtract>? LoadPortraitDataFromXml()
    {
        XDocument document;

        try
        {
            document = XDocument.Load(_options.XmlConfigFilePath);
        }
        catch (XmlException ex)
        {
            Logger.LogError(ex, "Failed to parse XML file from {FilePath}", _options.XmlConfigFilePath);
            Console.MarkupLineInterpolated($"[red]Failed to parse XML file from {_options.XmlConfigFilePath}[/]");

            return null;
        }

        Dictionary<string, PortraitExtract> portraitElements = [];

        foreach (XElement element in document.Root!.Elements())
        {
            string? image = element.Element("Image")?.Value;

            if (string.IsNullOrWhiteSpace(image))
                continue;

            portraitElements[image] = new PortraitExtract()
            {
                TextureSheetImage = image,
                IconSlotZeroRewardPortraitId = element.Element("Zero")?.Value ?? string.Empty,
                IconSlotOneRewardPortraitId = element.Element("One")?.Value ?? string.Empty,
                OriginalFileName = element.Element("File")?.Value ?? string.Empty,
            };
        }

        Logger.LogInformation("Loaded {Count} portrait elements from XML configuration.", portraitElements.Count);

        return portraitElements;
    }
}
