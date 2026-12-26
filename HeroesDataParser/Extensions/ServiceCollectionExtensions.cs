using Polly.Timeout;
using Serilog;
using System.Net;
using System.Net.Http.Headers;

namespace HeroesDataParser.Extensions;

public static class ServiceCollectionExtensions
{
    private const int HttpMaxRetryAttempts = 5;

    // the longest timeout that the resilience pipelines allow
    private static readonly TimeSpan _maxTryTimeout = TimeSpan.FromHours(24);

    extension(IServiceCollection services)
    {
        public IServiceCollection AddConfiguration(IConfigurationRoot configuration)
        {
            services.AddSingleton(configuration);
            services.Configure<RootOptions>(configuration.GetSection(nameof(RootOptions)));
            services.Configure<CASCExtractOptions>(configuration.GetSection(nameof(CASCExtractOptions)));
            services.Configure<MpqExtractOptions>(configuration.GetSection(nameof(MpqExtractOptions)));
            services.Configure<HttpClientOptions>(configuration.GetSection(nameof(HttpClientOptions)));
            services.Configure<JsonApplyOptions>(configuration.GetSection(nameof(JsonApplyOptions)));
            services.Configure<JsonCreateOptions>(configuration.GetSection(nameof(JsonCreateOptions)));
            services.Configure<GameStringTextFormatOptions>(configuration.GetSection(nameof(GameStringTextFormatOptions)));
            services.Configure<JsonSchemaExportOptions>(configuration.GetSection(nameof(JsonSchemaExportOptions)));
            services.Configure<PortraitInfoOptions>(configuration.GetSection(nameof(PortraitInfoOptions)));
            services.Configure<PortraitBattleNetCacheOptions>(configuration.GetSection(nameof(PortraitBattleNetCacheOptions)));
            services.Configure<PortraitExtractAutoOptions>(configuration.GetSection(nameof(PortraitExtractAutoOptions)));
            services.Configure<PortraitExtractOptions>(configuration.GetSection(nameof(PortraitExtractOptions)));

            services.AddLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddSerilog(Log.Logger, dispose: false);
            });

            return services;
        }

        public IServiceCollection AddCoreServices()
        {
            services.AddSingleton<IFileProvider>(sp => new PhysicalFileProvider(AppContext.BaseDirectory));
            services.AddRedaction();
            services.AddSingleton<ConnectionMonitor>();
            services.AddTransient<ConnectionMonitorHandler>();
            services
                .AddHttpClient(Constants.HttpClientBlizzard, ConfigureHttpClient)
                .AddHttpMessageHandler<ConnectionMonitorHandler>()
                .AddResilienceHandler("hdp-pipeline", (builder, context) =>
                {
                    builder
                        .AddRetry(new HttpRetryStrategyOptions()
                        {
                            ShouldHandle = args => HandleTransientHttpError(args.Outcome),
                            MaxRetryAttempts = HttpMaxRetryAttempts,
                            BackoffType = DelayBackoffType.Exponential,
                            Delay = TimeSpan.FromSeconds(2),
                        });

                    AddTryTimeout(builder, context.ServiceProvider);
                });

            // for the files missing from a local storage, which can be used without a connection, so there it has to give up quickly instead of holding up the installed files.
            // once the connections keep failing, the circuit breaker fails the requests right away, and tries one again after each break
            services
                .AddHttpClient(Constants.HttpClientBlizzardMissingFiles, ConfigureHttpClient)
                .AddResilienceHandler("hdp-missing-files-pipeline", (builder, context) =>
                {
                    builder
                        .AddCircuitBreaker(new HttpCircuitBreakerStrategyOptions()
                        {
                            // any response is a connection, even if the file is not on that server
                            ShouldHandle = args => ValueTask.FromResult(args.Outcome.Exception is HttpRequestException or TimeoutRejectedException),
                            FailureRatio = 0.9,
                            MinimumThroughput = 5,
                            SamplingDuration = TimeSpan.FromMinutes(2),
                            BreakDuration = TimeSpan.FromSeconds(30),
                        })
                        .AddRetry(new HttpRetryStrategyOptions()
                        {
                            // a try that timed out is not tried again, as it already took a while
                            ShouldHandle = args => args.Outcome.Exception is TimeoutRejectedException ? PredicateResult.False() : HandleTransientHttpError(args.Outcome),
                            MaxRetryAttempts = 2,
                            BackoffType = DelayBackoffType.Constant,
                            Delay = TimeSpan.FromSeconds(1),
                        });

                    AddTryTimeout(builder, context.ServiceProvider);
                });

            return services;
        }

        public IServiceCollection AddHDPServices()
        {
            services.AddSingleton<IParsingConfigurationService, ParsingConfigurationService>();
            services.AddSingleton<ICustomConfigurationService, CustomConfigurationService>();
            services.AddSingleton<IConfigurationLoaderService, ConfigurationLoaderService>();

            services.AddSingleton<ISerializedDataStoreService, SerializedDataStoreService>();
            services.AddSingleton<IJsonSerializerOptionService, JsonSerializerOptionService>();

            services.AddSingleton<ICASCStorageService, CASCStorageService>();
            services.AddSingleton<IHeroesStormLoaderService, HeroesStormLoaderService>();
            services.AddSingleton<IGameStringTextService, GameStringTextService>();

            services.AddDataParsers();
            services.AddImageWriters();
            services.AddCommandServices();

            services.AddSingleton<IPreLoaderService, PreLoaderService>();
            services.AddSingleton<IMainService, MainService>();

            services.AddSingleton<IResultSummaryService, ResultSummaryService>();
            services.AddSingleton<IPostCleanupService, PostCleanupService>();

            services.AddSingleton<IDataExtractorService, DataExtractorService>();
            services.AddSingleton<IMapDataExtractorService, MapDataExtractorService>();

            services.AddSingleton<IJsonDataFileWriterService, JsonDataFileWriterService>();
            services.AddSingleton<IJsonGameStringFileWriterService, JsonGameStringFileWriterService>();

            services.AddSingleton<IImageWriterService, ImageWriterService>();

            services.AddSingleton<IGameStringSerializerService, GameStringSerializerService>();

            // processors
            services.AddSingleton<IMainLocalePreProcessor, MainLocalePreProcessor>();
            services.AddSingleton<IMainLocaleProcessor, MainLocaleProcessor>();
            services.AddSingleton<IProcessorService, ProcessorService>();
            services.AddSingleton<IMapProcessorService, MapProcessorService>();
            services.AddSingleton<IXmlDataParserProcessor, XmlDataParserProcessor>();
            services.AddSingleton<IXmlMapDataParserProcessor, XmlMapDataParserProcessor>();
            services.AddSingleton<IJsonDataFileWriterProcessor, JsonDataFileWriterProcessor>();
            services.AddSingleton<IJsonGameStringFileWriterProcessor, JsonGameStringFileWriterProcessor>();
            services.AddSingleton<IImageParserProcessor, ImageParserProcessor>();

            return services;
        }

        public IServiceCollection AddResiliencePipelines()
        {
            services.AddResiliencePipeline(Constants.ImageWriterPipeline, pipeline =>
            {
                pipeline.AddRetry(new RetryStrategyOptions
                {
                    MaxRetryAttempts = 3,
                    Delay = TimeSpan.FromSeconds(1),
                    BackoffType = DelayBackoffType.Constant,
                    ShouldHandle = args => ValueTask.FromResult(args.Outcome.Exception is not null && ImageWriterService.IsRetryableException(args.Outcome.Exception)),
                });
            });
            services.AddResiliencePipeline(Constants.CASCFileExtractorPipeline, pipeline =>
            {
                pipeline.AddRetry(new RetryStrategyOptions
                {
                    MaxRetryAttempts = 3,
                    Delay = TimeSpan.FromSeconds(1),
                    BackoffType = DelayBackoffType.Constant,
                    ShouldHandle = args => ValueTask.FromResult(args.Outcome.Exception is not null && CASCExtractService.IsRetryableException(args.Outcome.Exception)),
                });
            });

            return services;
        }

        private IServiceCollection AddDataParsers()
        {
            // add all data parsers
            services.AddSingleton<IAbilityParser, AbilityParser>();
            services.AddSingleton<ITalentParser, TalentParser>();

            services.AddKeyedSingleton<IDataParser<AnnouncerPack>, AnnouncerPackParser>(typeof(AnnouncerPack));
            services.AddKeyedSingleton<IDataParser<Banner>, BannerParser>(typeof(Banner));
            services.AddKeyedSingleton<IDataParser<Boost>, BoostParser>(typeof(Boost));
            services.AddKeyedSingleton<IDataParser<Bundle>, BundleParser>(typeof(Bundle));
            services.AddKeyedSingleton<IDataParser<Emoticon>, EmoticonParser>(typeof(Emoticon));
            services.AddKeyedSingleton<IDataParser<EmoticonPack>, EmoticonPackParser>(typeof(EmoticonPack));
            services.AddKeyedSingleton<IDataParser<Hero>, HeroParser>(typeof(Hero));
            services.AddKeyedSingleton<IDataParser<LootChest>, LootChestParser>(typeof(LootChest));
            services.AddKeyedSingleton<IDataParser<Mount>, MountParser>(typeof(Mount));
            services.AddKeyedSingleton<IDataParser<MatchAward>, MatchAwardParser>(typeof(MatchAward));
            services.AddKeyedSingleton<IDataParser<PortraitPack>, PortraitPackParser>(typeof(PortraitPack));
            services.AddKeyedSingleton<IDataParser<RewardLicense>, RewardLicenseParser>(typeof(RewardLicense));
            services.AddKeyedSingleton<IDataParser<RewardPortrait>, RewardPortraitParser>(typeof(RewardPortrait));
            services.AddKeyedSingleton<IDataParser<Skin>, SkinParser>(typeof(Skin));
            services.AddKeyedSingleton<IDataParser<Spray>, SprayParser>(typeof(Spray));
            services.AddKeyedSingleton<IDataParser<TypeDescription>, TypeDescriptionParser>(typeof(TypeDescription));
            services.AddKeyedSingleton<IDataParser<Unit>, UnitParser>(typeof(Unit));
            services.AddKeyedSingleton<IDataParser<Veterancy>, VeterancyParser>(typeof(Veterancy));
            services.AddKeyedSingleton<IDataParser<VoiceLine>, VoiceLineParser>(typeof(VoiceLine));

            services.AddSingleton<IDataParser<Map>, MapParser>();

            // the ability links are not elements, so they have their own parser
            services.AddSingleton<IAbilLinkParser, AbilLinkParser>();

            // special for unit parser
            services.AddSingleton<IUnitParser, UnitParser>();

            return services;
        }

        private IServiceCollection AddImageWriters()
        {
            // add all image writers
            services.AddKeyedSingleton<IImageParser<AnnouncerPack>, AnnouncerPackImageParser>(typeof(AnnouncerPack));
            services.AddKeyedSingleton<IImageParser<Bundle>, BundleImageParser>(typeof(Bundle));
            services.AddKeyedSingleton<IImageParser<Emoticon>, EmoticonImageParser>(typeof(Emoticon));
            services.AddKeyedSingleton<IImageParser<MatchAward>, MatchAwardImageParser>(typeof(MatchAward));
            services.AddKeyedSingleton<IImageParser<Spray>, SprayImageParser>(typeof(Spray));
            services.AddKeyedSingleton<IImageParser<TypeDescription>, TypeDescriptionImageParser>(typeof(TypeDescription));
            services.AddKeyedSingleton<IImageParser<VoiceLine>, VoiceLineImageParser>(typeof(VoiceLine));

            services.AddKeyedSingleton<IImageParser<Map>, ReplayPreviewImageParser>(typeof(Map));
            services.AddKeyedSingleton<IImageParser<Map>, LoadingScreenImageParser>(typeof(Map));
            services.AddKeyedSingleton<IImageParser<Map>, MapObjectiveIconImageParser>(typeof(Map));
            services.AddKeyedSingleton<IImageParser<Map>, MinimapImageParser>(typeof(Map));

            services.AddKeyedSingleton<IImageParser<Hero>, HeroTalentImageParser>(typeof(Hero));
            services.AddKeyedSingleton<IImageParser<Hero>, HeroAbilityImageParser>(typeof(Hero));
            services.AddKeyedSingleton<IImageParser<Hero>, HeroAbilityTalentImageParser>(typeof(Hero));
            services.AddKeyedSingleton<IImageParser<Hero>, HeroPortraitImageParser>(typeof(Hero));
            services.AddKeyedSingleton<IImageParser<Unit>, UnitPortraitImageParser>(typeof(Unit));
            services.AddKeyedSingleton<IImageParser<Unit>, UnitAbilityImageParser>(typeof(Unit));
            services.AddKeyedSingleton<IImageParser<Unit>, UnitAbilityTalentImageParser>(typeof(Unit));

            return services;
        }

        private IServiceCollection AddCommandServices()
        {
            services.AddSingleton<ICASCExtractService, CASCExtractService>();
            services.AddSingleton<IMpqExtractService, MpqExtractService>();
            services.AddSingleton<ICDNCacheInfoService, CDNCacheInfoService>();
            services.AddSingleton<ICDNCacheDeleteService, CDNCacheDeleteService>();
            services.AddSingleton<IJsonApplyService, JsonApplyService>();
            services.AddSingleton<IJsonCreateService, JsonCreateService>();
            services.AddSingleton<IGameStringTextUpdateService, GameStringTextFormatService>();
            services.AddSingleton<IJsonSchemaExporterService, JsonSchemaExporterService>();
            services.AddSingleton<IPortraitInfoService, PortraitInfoService>();
            services.AddSingleton<IPortraitBattleNetCacheService, PortraitBattleNetCacheService>();
            services.AddSingleton<IPortraitExtractAutoService, PortraitExtractAutoService>();
            services.AddSingleton<IPortraitExtractService, PortraitExtractService>();
            services.AddSingleton<ILocalizedTextImportService, LocalizedTextImportService>();
            services.AddSingleton<ILocalizedTextExportService, LocalizedTextExportService>();

            return services;
        }
    }

    private static void ConfigureHttpClient(IServiceProvider serviceProvider, HttpClient httpClient)
    {
        // covers a request with all of its tries and the delays between them, so it has to be long enough for those (see AddTryTimeout for the timeout of a try).
        // it is still needed for a response that stalls after its headers, which is read outside of the pipeline
        httpClient.Timeout = GetTryTimeout(serviceProvider) is TimeSpan tryTimeout
            ? (tryTimeout * (HttpMaxRetryAttempts + 1)) + TimeSpan.FromMinutes(5)
            : Timeout.InfiniteTimeSpan;

        httpClient.DefaultRequestHeaders.UserAgent.Add(new ProductInfoHeaderValue(Constants.AppNameShort, AppVersion.GetAppVersion()));
    }

    // the timeout of each try, so it has to be added after the retry strategy
    private static void AddTryTimeout(ResiliencePipelineBuilder<HttpResponseMessage> builder, IServiceProvider serviceProvider)
    {
        if (GetTryTimeout(serviceProvider) is TimeSpan tryTimeout)
            builder.AddTimeout(tryTimeout);
    }

    // null for no timeout
    private static TimeSpan? GetTryTimeout(IServiceProvider serviceProvider)
    {
        int timeoutSeconds = serviceProvider.GetRequiredService<IOptions<HttpClientOptions>>().Value.TimeoutSeconds;

        if (timeoutSeconds == 0)
            return null;

        TimeSpan tryTimeout = TimeSpan.FromSeconds(timeoutSeconds);

        return tryTimeout < _maxTryTimeout ? tryTimeout : _maxTryTimeout;
    }

    private static ValueTask<bool> HandleTransientHttpError(Outcome<HttpResponseMessage> outcome) => outcome switch
    {
        { Exception: HttpRequestException } => PredicateResult.True(),
        { Exception: TimeoutRejectedException } => PredicateResult.True(),
        { Result.StatusCode: HttpStatusCode.RequestTimeout } => PredicateResult.True(),
        { Result.StatusCode: HttpStatusCode.TooManyRequests } => PredicateResult.True(),
        { Result.StatusCode: >= HttpStatusCode.InternalServerError } => PredicateResult.False(),
        _ => PredicateResult.False(),
    };
}