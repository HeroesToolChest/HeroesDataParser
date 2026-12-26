namespace HeroesDataParser.Infrastructure.Commands.CDNCacheCommands;

// the number of files in the cdn-cache directory and their total size in bytes
public readonly record struct CDNCacheFileTotals(int FileCount, long TotalSize)
{
    public static CDNCacheFileTotals Get(DirectoryInfo directory)
    {
        // links are not followed, as deleting the directory does not delete what they point to
        EnumerationOptions enumerationOptions = new()
        {
            RecurseSubdirectories = true,
            AttributesToSkip = FileAttributes.ReparsePoint,
            IgnoreInaccessible = false,
        };

        int fileCount = 0;
        long totalSize = 0;

        foreach (FileInfo file in directory.EnumerateFiles("*", enumerationOptions))
        {
            fileCount++;
            totalSize += file.Length;
        }

        return new CDNCacheFileTotals(fileCount, totalSize);
    }
}
