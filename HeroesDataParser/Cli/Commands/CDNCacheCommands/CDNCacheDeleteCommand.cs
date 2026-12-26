namespace HeroesDataParser.Cli.Commands.CDNCacheCommands;

public class CDNCacheDeleteCommand : Command<CDNCacheDeleteSettings>
{
    private readonly ILogger<CDNCacheDeleteCommand> _logger;
    private readonly ICDNCacheDeleteService _cdnCacheDeleteService;

    public CDNCacheDeleteCommand(ILogger<CDNCacheDeleteCommand> logger, ICDNCacheDeleteService cdnCacheDeleteService)
    {
        _logger = logger;
        _cdnCacheDeleteService = cdnCacheDeleteService;
    }

    public override int Execute(CommandContext context, CDNCacheDeleteSettings settings, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting {CommandName}", nameof(CDNCacheDeleteCommand));

        bool result = _cdnCacheDeleteService.Delete();

        return result ? 0 : 1;
    }
}
