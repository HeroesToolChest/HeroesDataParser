namespace HeroesDataParser.Core.Models;

public class SummaryImageItem : SummaryItem
{
    // the images that were tried and could not be written; in a cancelled run, the rest of the images that were not written were never tried
    public int FailedCount { get; init; }
}
