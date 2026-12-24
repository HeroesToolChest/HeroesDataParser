namespace HeroesDataParser.Core;

public interface IResultSummaryService
{
    int JsonDataFilesWritten { get; set; }

    int JsonDataFilesTotal { get; set; }

    int ImageFilesWritten { get; set; }

    int ImageFilesTotal { get; set; }

    int GameStringFilesWritten { get; set; }

    int GameStringFilesTotal { get; set; }

    // set by a service that stopped early because the run was cancelled, so the summary only covers what was done before it stopped
    bool IsCancelled { get; set; }

    // whether any data was not parsed or any file was not written; in a cancelled run that includes the images the cancel skipped
    bool HasFailures { get; }

    // from the first locale to the last image written, so without the initial loading of the heroes data
    TimeSpan TotalParsingTime { get; set; }

    // the data items added so far, in the order they were added
    IReadOnlyList<SummaryDataItem> SummaryDataItems { get; }

    void AddSummaryDataItem(string dataType, int parsedCount, int totalCount, StormLocale stormLocale, string? mapName = null);

    void AddSummaryImageItem(string dataType, int parsedCount, int totalCount, int failedCount = 0);

    void PrintSummary();
}
