namespace HeroesDataParser.Cli.Commands;

public class MpqExtractCommand : AsyncCommand<MpqExtractSettings>
{
    private readonly ILogger<MpqExtractCommand> _logger;
    private readonly MpqExtractOptions _options;
    private readonly IMpqExtractService _mpqExtractService;

    public MpqExtractCommand(ILogger<MpqExtractCommand> logger, IOptions<MpqExtractOptions> options, IMpqExtractService mpqExtractService)
    {
        _logger = logger;
        _options = options.Value;
        _mpqExtractService = mpqExtractService;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, MpqExtractSettings settings, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting {CommandName}", nameof(MpqExtractCommand));

        SetOptions(settings);

        bool result = await _mpqExtractService.Extract(cancellationToken);

        return result ? 0 : 1;
    }

    private void SetOptions(MpqExtractSettings settings)
    {
        _options.FilePath = settings.FilePath.FullName;
        _options.IncludeFilters = new HashSet<string>(settings.IncludeFilters, StringComparer.OrdinalIgnoreCase);
        _options.ExcludeFilters = new HashSet<string>(settings.ExcludeFilters, StringComparer.OrdinalIgnoreCase);
        _options.Flatten = settings.Flatten;

        if (settings.DuplicateHandling is not null)
            _options.DuplicateHandling = settings.DuplicateHandling.Value;

        if (settings.OutputDirectory is null)
            _options.OutputDirectory = Path.Combine(Path.GetFullPath("."), Path.GetFileNameWithoutExtension(settings.FilePath.Name));
        else
            _options.OutputDirectory = settings.OutputDirectory.FullName;
    }
}
