namespace HeroesDataParser.Cli.Commands.CDNCacheCommands;

public class CDNCacheInfoCommand : Command<CDNCacheInfoSettings>
{
    private readonly ILogger<CDNCacheInfoCommand> _logger;
    private readonly ICDNCacheInfoService _cdnCacheInfoService;

    public CDNCacheInfoCommand(ILogger<CDNCacheInfoCommand> logger, ICDNCacheInfoService cdnCacheInfoService)
    {
        _logger = logger;
        _cdnCacheInfoService = cdnCacheInfoService;
    }

    public override int Execute(CommandContext context, CDNCacheInfoSettings settings, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting {CommandName}", nameof(CDNCacheInfoCommand));

        bool result = _cdnCacheInfoService.DisplayInfo();

        return result ? 0 : 1;
    }
}
