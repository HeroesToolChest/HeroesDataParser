namespace HeroesDataParser.Cli.Commands;

public class CASCExtractCommand : AsyncCommand<CASCExtractSettings>
{
    private const string HdpFilter = ":hdp:";
    private static readonly string[] _specialFilters = [CASCExtractSettings.AllIncludePattern, HdpFilter];

    private readonly IAnsiConsole _console;
    private readonly ILogger<CASCExtractCommand> _logger;
    private readonly CASCExtractOptions _options;
    private readonly HttpClientOptions _httpClientOptions;
    private readonly CDNCacheOptions _cdnCacheOptions;
    private readonly ICASCExtractService _cascExtractService;

    public CASCExtractCommand(
        IAnsiConsole console,
        ILogger<CASCExtractCommand> logger,
        IOptions<CASCExtractOptions> options,
        IOptions<HttpClientOptions> httpClientOptions,
        IOptions<CDNCacheOptions> cdnCacheOptions,
        ICASCExtractService cascExtractService)
    {
        _console = console;
        _logger = logger;
        _options = options.Value;
        _httpClientOptions = httpClientOptions.Value;
        _cdnCacheOptions = cdnCacheOptions.Value;
        _cascExtractService = cascExtractService;
    }

    public override async Task<int> ExecuteAsync(CommandContext context, CASCExtractSettings settings, CancellationToken cancellationToken)
    {
        _logger.LogInformation("Starting {CommandName}", nameof(CASCExtractCommand));

        if (settings.Threads is not null)
        {
            _logger.LogWarning("{DeprecatedOption} is deprecated, use {Option} instead", CASCExtractSettings.DeprecatedThreadsOption, CASCExtractSettings.ConcurrencyOption);
            _console.MarkupLineInterpolated($"[yellow]Warning: {CASCExtractSettings.DeprecatedThreadsOption} is deprecated and will be removed in a future version, use {CASCExtractSettings.ConcurrencyOption} instead[/]");
        }

        SetOptions(settings);

        bool result = await _cascExtractService.RootDirectoryExtract(cancellationToken);

        return result ? 0 : 1;
    }

    private void SetOptions(CASCExtractSettings settings)
    {
        _options.StorageLoad.Type = settings.StorageType;
        _options.StorageLoad.Path = settings.StorageDirectory?.FullName;
        _options.StorageLoad.Ptr = settings.IsPtr;
        _options.Flatten = settings.Flatten;

        if (settings.DuplicateHandling is not null)
            _options.DuplicateHandling = settings.DuplicateHandling.Value;

        if (settings.IncludeFilters.Contains(CASCExtractSettings.AllIncludePattern))
        {
            _options.IncludeFilters = [CASCExtractSettings.AllIncludePattern];
        }
        else if (settings.IncludeFilters.Any(x => x.Contains(HdpFilter)))
        {
            _options.IncludeFilters = [
                "**/gamestrings.txt",
                "**/buildid.txt",
                "**/assets.txt",
                "**/*.xml",
                "**/*.s2mv",
                "**/*.s2ma",
                "**/*.stormstyle",
                "**/*.stormlayout",
                "**/documentinfo",
            ];
        }

        _options.IncludeFilters.UnionWith(settings.IncludeFilters.Except(_specialFilters).Select(x => x.Replace('\\', '/')));
        _options.ExcludeFilters = new HashSet<string>(settings.ExcludeFilters, StringComparer.OrdinalIgnoreCase);

        _options.Concurrency = settings.EffectiveConcurrency;

        if (settings.OutputDirectory is not null)
            _options.OutputDirectory = settings.OutputDirectory.FullName;

        _httpClientOptions.TimeoutSeconds = settings.HttpTimeout;

        CDNCacheSettingsHelpers.SetOptions(settings, _cdnCacheOptions);
    }
}