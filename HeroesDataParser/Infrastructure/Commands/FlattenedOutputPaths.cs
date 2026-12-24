namespace HeroesDataParser.Infrastructure.Commands;

/// <summary>
/// Gets the output paths for extracting files from different directories into a single directory.
/// </summary>
internal static class FlattenedOutputPaths
{
    /// <summary>
    /// Gets the file name that each file is extracted to. The files are gone through in the order of their paths, which decides the first and last of the duplicates.
    /// </summary>
    /// <param name="filePaths">The paths of the files to extract.</param>
    /// <param name="getFileName">Gets the file name to extract a file to from its path.</param>
    /// <param name="duplicateHandling">How to handle duplicate file names, which are compared case-insensitively.</param>
    /// <param name="logger">The logger.</param>
    /// <param name="console">The console, for displaying a duplicate as an error.</param>
    /// <returns>The file names by the paths of the files, or <see langword="null"/> if there is a duplicate and <paramref name="duplicateHandling"/> is <see cref="ExtractDuplicateHandling.Error"/>.</returns>
    public static Dictionary<string, string>? Create(IEnumerable<string> filePaths, Func<string, string> getFileName, ExtractDuplicateHandling duplicateHandling, ILogger logger, IAnsiConsole console)
    {
        // for final output paths, key is original file path, value is output path (to extract)
        Dictionary<string, string> outputPathByOriginalFilePath = new(StringComparer.OrdinalIgnoreCase);

        // for finding duplicates
        Dictionary<string, string> originalFilePathByFileName = new(StringComparer.OrdinalIgnoreCase);

        // for generating appended names to avoid duplicates
        Dictionary<string, int> suffixCounterByFileName = new(StringComparer.OrdinalIgnoreCase);

        IOrderedEnumerable<string> orderedFiles = filePaths.OrderBy(x => x, StringComparer.OrdinalIgnoreCase);

        foreach (string filePath in orderedFiles)
        {
            string fileName = getFileName(filePath);

            if (originalFilePathByFileName.TryGetValue(fileName, out string? existingFilePath))
            {
                // duplicates
                switch (duplicateHandling)
                {
                    case ExtractDuplicateHandling.Error:
                        logger.LogError("Duplicate file name {FileName}: {FilePath} conflicts with {ExistingFilePath}", fileName, filePath, existingFilePath);
                        console.MarkupLineInterpolated($"[red]Error: Duplicate file name '{fileName}': {filePath} conflicts with {existingFilePath}[/]");
                        return null;
                    case ExtractDuplicateHandling.Ignore:
                        logger.LogTrace("Ignoring duplicate file name: {FileName} (original: {ExistingFilePath}, duplicate: {FilePath})", fileName, existingFilePath, filePath);
                        continue; // keeps the first occurrence and ignores the duplicate
                    case ExtractDuplicateHandling.Overwrite:
                        logger.LogTrace("Overwriting duplicate file name: {FileName} (original: {ExistingFilePath}, duplicate: {FilePath})", fileName, existingFilePath, filePath);
                        outputPathByOriginalFilePath.Remove(existingFilePath);
                        break; // keeps the last occurrence
                    case ExtractDuplicateHandling.Append:
                        fileName = GetAppendedName(fileName, originalFilePathByFileName, suffixCounterByFileName);
                        break;
                    default:
                        throw new InvalidOperationException($"Unknown duplicate handling: {duplicateHandling}");
                }
            }

            originalFilePathByFileName[fileName] = filePath;
            outputPathByOriginalFilePath[filePath] = fileName;
        }

        return outputPathByOriginalFilePath;
    }

    internal static string GetAppendedName(string fileName, Dictionary<string, string> originalFilePathByFileName, Dictionary<string, int> suffixCounterByFileName)
    {
        string nameWithoutExtension = Path.GetFileNameWithoutExtension(fileName);
        string extension = Path.GetExtension(fileName);

        for (int i = suffixCounterByFileName.GetValueOrDefault(fileName) + 1; ; i++)
        {
            string newFileName = $"{nameWithoutExtension} ({i}){extension}";

            // check if the new file name already exists as a file name
            if (originalFilePathByFileName.ContainsKey(newFileName))
                continue;

            suffixCounterByFileName[fileName] = i;

            return newFileName;
        }
    }
}
