using Heroes.Element;
using SixLabors.ImageSharp;

namespace HeroesDataParser.Infrastructure.Commands.PortraitCommands;

public abstract class PortraitExtractBase : PortraitBase
{
    private const int PortraitWidth = 152;
    private const int PortraitHeight = 152;

    protected PortraitExtractBase(ILogger logger, IAnsiConsole console)
        : base(logger, console)
    {
    }

    protected string OutputDirectory { get; set; } = string.Empty;

    /// <summary>
    /// Loads the reward portraits of a data file. An error is displayed if the file can't be used.
    /// </summary>
    /// <param name="filePath">The path of the reward portraits data file.</param>
    /// <returns>The reward portraits, or <see langword="null"/> if the file can't be used.</returns>
    protected async Task<List<RewardPortrait>?> GetRewardPortraits(string filePath)
    {
        using JsonDocument? jsonDocument = await ItemsJsonFile.LoadData(filePath, DataType.RewardPortraitData, Logger, Console);
        if (jsonDocument is null)
            return null;

        using RewardPortraitDataDocument rewardPortraitDataDocument = RewardPortraitDataDocument.Load(jsonDocument);

        return [.. rewardPortraitDataDocument.GetElements()];
    }

    // IsUpToDate is false if a portrait of the texture sheet was not found in the image
    protected async Task<(bool IsUpToDate, int ExtractedCount)> ExtractImageFiles(List<RewardPortrait> rewardPortraits, string cacheTextureSheetImageFilePath, string textureSheetImageLookup, bool deleteTextureSheet)
    {
        if (!File.Exists(cacheTextureSheetImageFilePath))
        {
            Logger.LogWarning("Could not find the texture sheet image file at {CacheTextureSheetImageFilePath}", cacheTextureSheetImageFilePath);
            Console.MarkupLineInterpolated($"[yellow]Could not find the file {cacheTextureSheetImageFilePath}[/]");

            return (false, 0);
        }

        using DDSImage? image = LoadTextureSheet(cacheTextureSheetImageFilePath);
        if (image is null || !IsLargeEnough(image, rewardPortraits, cacheTextureSheetImageFilePath, textureSheetImageLookup))
            return (false, 0);

        bool isUpToDate = true;

        Directory.CreateDirectory(OutputDirectory);

        Console.WriteLine("Extracting portraits from texture sheet...");

        int count = 0;

        foreach (RewardPortrait rewardPortrait in rewardPortraits)
        {
            if (!textureSheetImageLookup.Equals(rewardPortrait.TextureSheet.Image, StringComparison.Ordinal))
                continue;

            string fileName = $"storm_portrait_{rewardPortrait.Id.ToLowerInvariant()}.png";

            int iconSlot = rewardPortrait.IconSlot;
            int? columns = rewardPortrait.TextureSheet.Columns;
            int? rows = rewardPortrait.TextureSheet.Rows;

            if (!columns.HasValue || !rows.HasValue)
                continue;

            Point point = new((iconSlot % columns.Value) * PortraitWidth, (iconSlot / rows.Value) * PortraitWidth);
            SixLabors.ImageSharp.Size size = new(PortraitWidth, PortraitHeight);

            if (image.IsSolidColor(point, size))
            {
                isUpToDate = false;
                Console.MarkupLineInterpolated($"[yellow]Skipping {fileName} because it was not found.[/]");
            }
            else
            {
                await image.Save(Path.Combine(OutputDirectory, fileName), point, size);

                count++;

                Console.WriteLine(fileName);
            }
        }

        // kept if nothing was extracted, since it is then likely the wrong texture sheet
        if (deleteTextureSheet && count == 0)
        {
            Logger.LogWarning("No portraits were extracted, not deleting the texture sheet image file at {CacheTextureSheetImageFilePath}", cacheTextureSheetImageFilePath);
            Console.MarkupLine("[yellow]Texture sheet not deleted, no portraits were extracted from it[/]");
        }
        else if (deleteTextureSheet)
        {
            File.Delete(cacheTextureSheetImageFilePath);

            Logger.LogInformation("Deleted the texture sheet image file at {CacheTextureSheetImageFilePath}", cacheTextureSheetImageFilePath);
            Console.WriteLine("Texture sheet deleted.");
        }

        Logger.LogDebug("{Count} portrait images extracted to {OutputDirectory}", count, OutputDirectory);

        Console.WriteLine();
        Console.WriteLine($"{count} portrait images extracted to {OutputDirectory}");

        return (isUpToDate, count);
    }

    private DDSImage? LoadTextureSheet(string filePath)
    {
        try
        {
            return new DDSImage(filePath);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "Failed to load the texture sheet image file {FilePath}", filePath);
            Console.MarkupLineInterpolated($"[red]{filePath} is not a valid texture sheet image file[/]");

            return null;
        }
    }

    private bool IsLargeEnough(DDSImage image, List<RewardPortrait> rewardPortraits, string filePath, string textureSheetImage)
    {
        List<RewardPortrait> textureSheetPortraits = [.. rewardPortraits.Where(x => textureSheetImage.Equals(x.TextureSheet.Image, StringComparison.Ordinal))];

        int width = textureSheetPortraits.Select(x => x.TextureSheet.Columns ?? 0).DefaultIfEmpty().Max() * PortraitWidth;
        int height = textureSheetPortraits.Select(x => x.TextureSheet.Rows ?? 0).DefaultIfEmpty().Max() * PortraitHeight;

        if (image.Width >= width && image.Height >= height)
            return true;

        Logger.LogError("The image file {FilePath} is too small to be {TextureSheetImage}, it is {ImageWidth}x{ImageHeight} instead of {Width}x{Height}", filePath, textureSheetImage, image.Width, image.Height, width, height);
        Console.MarkupLineInterpolated($"[red]{filePath} is too small to be the texture sheet, it is {image.Width}x{image.Height} instead of {width}x{height}[/]");

        return false;
    }
}
