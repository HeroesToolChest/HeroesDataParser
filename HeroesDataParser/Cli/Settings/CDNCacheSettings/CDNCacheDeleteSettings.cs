using System.ComponentModel;

namespace HeroesDataParser.Cli.Settings.CDNCacheSettings;

public class CDNCacheDeleteSettings : CDNCacheSettings
{
    [CommandOption("-y|--yes")]
    [Description("Delete the directory without asking for confirmation")]
    public bool SkipConfirmation { get; init; }
}
