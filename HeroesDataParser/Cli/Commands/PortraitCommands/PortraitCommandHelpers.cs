namespace HeroesDataParser.Cli.Commands.PortraitCommands;

public static class PortraitCommandHelpers
{
    private const string UseOptionMessage = "[red]Use the -c, --battlenet-cache option to specify the directory[/]";

    public static bool SetBattleNetCacheDirectory(IAnsiConsole console, PortraitCacheOptions options)
    {
        return SetBattleNetCacheDirectory(console, options, Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData));
    }

    internal static bool SetBattleNetCacheDirectory(IAnsiConsole console, PortraitCacheOptions options, string programDataPath)
    {
        if (string.IsNullOrWhiteSpace(programDataPath))
        {
            console.MarkupLine("[red]Could not find the common application data folder[/]");
            console.MarkupLine(UseOptionMessage);

            return false;
        }

        string cachePath = Path.Combine(programDataPath, "Blizzard Entertainment", "Battle.net", "Cache");

        if (!Directory.Exists(cachePath))
        {
            console.MarkupLineInterpolated($"[red]Could not find the Battle.net cache directory at {cachePath}[/]");
            console.MarkupLine(UseOptionMessage);

            return false;
        }

        options.BattleNetCacheDirectory = cachePath;

        return true;
    }
}
