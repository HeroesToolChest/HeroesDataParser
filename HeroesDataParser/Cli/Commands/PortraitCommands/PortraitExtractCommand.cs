namespace HeroesDataParser.Cli.Commands.PortraitCommands;

public class PortraitExtractCommand : AsyncCommand<PortraitExtractSettings>
{
    private readonly ILogger<PortraitExtractCommand> _logger;
    private readonly PortraitExtractOptions _options;
    private readonly IAnsiConsole _console;
    private readonly IPortraitExtractService _portraitExtractService;

    public PortraitExtractCommand(
        ILogger<PortraitExtractCommand> logger,
        IOptions<PortraitExtractOptions> options,
        IAnsiConsole console,
        IPortraitExtractService portraitExtractService)
    {
        _logger = logger;
        _options = options.Value;
        _console = console;
        _portraitExtractService = portraitExtractService;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, PortraitExtractSettings settings, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting {CommandName}", nameof(PortraitExtractCommand));

        bool isMissingOption = string.IsNullOrWhiteSpace(settings.TextureSheetImage) || settings.CacheTextureSheetImage is null;

        // the missing options can't be asked for, e.g. when run from a script
        if (isMissingOption && !_console.Profile.Capabilities.Interactive)
        {
            _logger.LogError("Missing options in a non-interactive console");
            _console.MarkupLine("[red]The --texture-sheet-image and --cache-texture-sheet-image options are both required, since the console does not allow input[/]");

            return 1;
        }

        string outputDirectory;
        if (settings.OutputDirectory is null)
            outputDirectory = Path.Combine(Path.GetFullPath("."), Constants.ImagesDirectory, Constants.PortraitRewardsDirectory);
        else
            outputDirectory = settings.OutputDirectory.FullName;

        _options.OutputDirectory = outputDirectory;
        _options.RewardPortraitDataFilePath = settings.FilePath.FullName;
        _options.DeleteTextureSheet = settings.DeleteTextureSheet;

        if (!await _portraitExtractService.LoadRewardPortraits())
            return 1;

        if (string.IsNullOrWhiteSpace(settings.TextureSheetImage))
        {
            do
            {
                _options.RewardPortraitTextureSheetImage = _console.Ask<string>("Enter the texturesheet image (from rewardportraitdata): ").Trim('"');
            }
            while (!_portraitExtractService.HasTextureSheetImage());
        }
        else
        {
            _options.RewardPortraitTextureSheetImage = settings.TextureSheetImage;

            if (!_portraitExtractService.HasTextureSheetImage())
                return 1;
        }

        if (settings.CacheTextureSheetImage is null)
        {
            _portraitExtractService.DisplayAvailablePortraits();

            do
            {
                ReadOnlySpan<char> filePathSpan = _console.Ask<string>("Enter the texturesheet image file path (from battle.net cache): ").AsSpan().Trim('"');

                if (filePathSpan.StartsWith('\'') && filePathSpan.EndsWith('\''))
                    filePathSpan = filePathSpan[1..^1];

                string filePath = filePathSpan.ToString();

                if (!File.Exists(filePath))
                {
                    _console.MarkupLineInterpolated($"[red]File does not exist at path: {filePath}[/]");

                    continue;
                }

                _options.CacheTextureSheetImageFilePath = filePath;
                _console.WriteLine();

                break;
            }
            while (true);
        }
        else
        {
            _options.CacheTextureSheetImageFilePath = settings.CacheTextureSheetImage.FullName;
        }

        bool result = await _portraitExtractService.Extract();

        return result ? 0 : 1;
    }
}
