namespace HeroesDataParser.Cli.Commands.CDNCacheCommands;

public class CDNCacheDeleteCommand : AsyncCommand<CDNCacheDeleteSettings>
{
    private readonly ILogger<CDNCacheDeleteCommand> _logger;
    private readonly CDNCacheDeleteOptions _options;
    private readonly ICDNCacheDeleteService _cdnCacheDeleteService;

    public CDNCacheDeleteCommand(ILogger<CDNCacheDeleteCommand> logger, IOptions<CDNCacheDeleteOptions> options, ICDNCacheDeleteService cdnCacheDeleteService)
    {
        _logger = logger;
        _options = options.Value;
        _cdnCacheDeleteService = cdnCacheDeleteService;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, CDNCacheDeleteSettings settings, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting {CommandName}", nameof(CDNCacheDeleteCommand));

        _options.SkipConfirmation = settings.SkipConfirmation;

        bool result = await _cdnCacheDeleteService.Delete(cancellationToken);

        return result ? 0 : 1;
    }
}
