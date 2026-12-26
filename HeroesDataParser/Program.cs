using Polly.Timeout;
using Serilog;
using System.Text;

Console.OutputEncoding = Encoding.UTF8;

SetAppCulture();

IConfigurationRoot? configuration = AppSettings.Load(AppContext.BaseDirectory, AnsiConsole.Console);
if (configuration is null)
    return 1;

AppPaths.Initialize(configuration);

if (!AppPaths.CanWriteTo(SerilogLogging.LogDirectoryName, AnsiConsole.Console))
    return 1;

Log.Logger = new LoggerConfiguration()
    .Enrich.FromLogContext()
    .ReadFrom.Configuration(configuration)
    .WriteTo.Async(SerilogLogging.LoggerConfigure(), bufferSize: 500, blockWhenFull: true)
    .CreateLogger();

int exitCode = 0;

using CancellationTokenSource cancellationTokenSource = new();

void CancelKeyPressHandler(object? o, ConsoleCancelEventArgs e)
{
    if (cancellationTokenSource.IsCancellationRequested)
        return;

    e.Cancel = true;

    Log.Warning("Cancellation requested");
    AnsiConsole.MarkupLine("[yellow]Cancelling... press Ctrl+C again to exit immediately[/]");

    cancellationTokenSource.Cancel();
}

Console.CancelKeyPress += CancelKeyPressHandler;

try
{
    Log.Information($"HDP v{AppVersion.GetAppVersion()}");

    ServiceCollection services = new();
    services.AddConfiguration(configuration);
    services.AddCoreServices();
    services.AddHDPServices();
    services.AddResiliencePipelines();
    services.PostConfigureAll<RootOptions>(options =>
    {
        options.CurrentLocale = StormLocale.ENUS;
        options.AppVersion = AppVersion.GetAppVersion();

        if (!options.GameStringText.ReplaceFontConstantVars)
            options.GameStringText.PreserveFontConstantVars = false;

        if (!options.GameStringText.ReplaceFontStylesVars)
            options.GameStringText.PreserveFontStyleVars = false;
    });

    TypeRegistrar registrar = new(services);
    CommandApp<RootCommand> app = new(registrar);
    app.Configure(config =>
    {
        config.SetApplicationName(Constants.AppNameLower);
        config.SetApplicationVersion(AppVersion.GetAppVersion());
        config.UseStrictParsing();
        config.CaseSensitivity(CaseSensitivity.None);
        config.PropagateExceptions();
#if DEBUG
        config.ValidateExamples();
#endif
        config.AddCommand<CASCExtractCommand>("casc-extract")
            .WithDescription("Extract data files from a Heroes of the Storm directory or from online");

        config.AddCommand<MpqExtractCommand>("mpq-extract")
            .WithDescription("Extract the files from an MPQ file (.s2ma or .StormReplay)");

        config.AddBranch<CDNCacheSettings>("cdn-cache", cdnCache =>
        {
            cdnCache.SetDescription("CDN cache operations");

            cdnCache.AddCommand<CDNCacheInfoCommand>("info")
                .WithDescription("Display the location and size of the cdn-cache directory");

            cdnCache.AddCommand<CDNCacheDeleteCommand>("delete")
                .WithDescription("Delete the cdn-cache directory, which has the files downloaded from Blizzard's servers");
        });

        config.AddBranch<JsonPatchSettings>("json-patch", jsonPatch =>
        {
            jsonPatch.SetDescription("JSON patching operations");

            jsonPatch.AddCommand<JsonApplyCommand>("apply")
                .WithDescription("Patch a JSON file with a JSON patch file");

            jsonPatch.AddCommand<JsonCreateCommand>("create")
                .WithDescription("Create a JSON patch file from two JSON files");
        });

        config.AddBranch<GameStringTextSettings>("gamestring-text", gamestringText =>
        {
            gamestringText.SetDescription("Gamestring text formatting and conversion operations");

            gamestringText.AddCommand<GameStringTextFormatCommand>("format")
                .WithDescription("Format gamestring text in a data or gamestring file");
        });

        config.AddBranch<LocalizedTextSettings>("localized-text", localizedText =>
        {
            localizedText.SetDescription("Localized text operations");

            localizedText.AddCommand<LocalizedTextImportCommand>("import")
                .WithDescription("Copy over gamestrings from a gamestrings file to a data file");

            localizedText.AddCommand<LocalizedTextExportCommand>("export")
                .WithDescription("Copy over or extract gamestrings from a data file to a gamestrings file");
        });

        config.AddBranch<JsonSchemaSettings>("schema", schema =>
        {
            schema.SetDescription("JSON schema operations");

            schema.AddBranch<JsonSchemaExportSettings>("export", export =>
            {
                export.SetDescription("JSON schema export operations");
                export.AddCommand<JsonSchemaExportDataCommand>("data")
                    .WithDescription("Export JSON schema for data files");

                export.AddCommand<JsonSchemaExportGameStringCommand>("gamestrings")
                    .WithDescription("Export JSON schema for the gamestrings file");
            });
        });

        config.AddBranch<PortraitSettings>("portrait", portrait =>
        {
            portrait.SetDescription("Reward portrait data operations");
            portrait.AddCommand<PortraitInfoCommand>("info")
                .WithDescription("Display information about a reward portraits data file");

            portrait.AddCommand<PortraitBattleNetCacheCommand>("battlenet-cache")
                .WithDescription("Copy .wafl files from the Battle.net cache directory or a custom directory to the output directory");

            portrait.AddCommand<PortraitExtractCommand>("extract")
                .WithDescription("Extract reward portraits from texture sheets");

            portrait.AddCommand<PortraitExtractAutoCommand>("extract-auto")
                .WithDescription("Automatically extract reward portraits from texture sheets");
        });
    });

    exitCode = await app.RunAsync(args, cancellationTokenSource.Token);
}
catch (CommandParseException ex)
{
    Log.Error(ex, "Command line parsing error");
    AnsiConsole.MarkupLineInterpolated($"[red]{ex.Message}[/]");

    exitCode = -1;
}
catch (CommandRuntimeException ex)
{
    Log.Error(ex, "Command line runtime error");
    AnsiConsole.MarkupLineInterpolated($"[red]{ex.Message}[/]");

    exitCode = -1;
}
catch (Exception ex) when (Find<TimeoutRejectedException>(ex) is { } timeoutEx)
{
    // the last try of a request timed out. It has an inner OperationCanceledException, so it is checked before those
    WriteTimeout(ex, timeoutEx);

    exitCode = 1;
}
catch (Exception ex) when (Find<OperationCanceledException>(ex) is { } canceledEx)
{
    // the commands handle their own cancellation, so this is only reached by a cancel that was not plumbed through
    if (cancellationTokenSource.IsCancellationRequested)
    {
        Log.Warning(ex, "Cancelled");
        AnsiConsole.MarkupLine("[yellow]Cancelled[/]");
    }
    else if (canceledEx.InnerException is TimeoutException)
    {
        // HttpClient.Timeout, which covers all the tries of a request
        WriteTimeout(ex, canceledEx);
    }
    else
    {
        Log.Error(ex, "Task was canceled");

        WriteMessages(ex, canceledEx);
    }

    exitCode = 1;
}
catch (Exception ex) when (Find<HttpRequestException>(ex) is { StatusCode: null } requestEx)
{
    // no response, after all the tries of a request
    Log.Error(ex, "Could not connect to Blizzard's servers");

    WriteMessages(ex, requestEx);
    AnsiConsole.MarkupLine("[yellow]Could not connect to Blizzard's servers. Check the internet connection and try again.[/]");

    exitCode = 1;
}
catch (Exception ex)
{
    Log.Fatal(ex, "Application error");
    AnsiConsole.MarkupLine("[red]An application error occurred. Check logs for more details.[/]");

    exitCode = 1;
}
finally
{
    // removed before the token source is disposed
    Console.CancelKeyPress -= CancelKeyPressHandler;

    Log.Information("HPD done");

    RunLogRententionPolicy();

    await Log.CloseAndFlushAsync();
}

return exitCode;

static void SetAppCulture()
{
    CultureInfo cultureInfo = new("en-US");
    CultureInfo.DefaultThreadCurrentCulture = cultureInfo;
    CultureInfo.DefaultThreadCurrentUICulture = cultureInfo;
}

// the first exception of a type (or derived from it) in the exception or its inner exceptions
static TException? Find<TException>(Exception ex)
    where TException : Exception
{
    for (Exception? current = ex; current is not null; current = current.InnerException)
    {
        if (current is TException foundEx)
            return foundEx;
    }

    return null;
}

// TACTLib tries the next CDN host when a download times out, so in practice this is a request to the version server
static void WriteTimeout(Exception ex, Exception timeoutEx)
{
    Log.Error(ex, "A request to Blizzard's servers timed out");

    WriteMessages(ex, timeoutEx);
    AnsiConsole.MarkupLine("[yellow]A request to Blizzard's servers timed out. Try again, or use a larger --http-timeout (0 for no timeout).[/]");
}

// the messages of the exception and its inner exceptions, down to and including the last one
static void WriteMessages(Exception ex, Exception last)
{
    for (Exception? current = ex; current is not null; current = current.InnerException)
    {
        AnsiConsole.MarkupLineInterpolated($"[red]{current.Message}[/]");

        if (current == last)
            break;
    }
}

static void RunLogRententionPolicy()
{
    FileInfo[] allLogFiles = new DirectoryInfo(SerilogLogging.LogDirectoryPath)
       .GetFiles($"{SerilogLogging.LogPrefixName}*.txt");

    Log.Information($"Log Retention: Found {allLogFiles.Length} log files. Keeping latest {SerilogLogging.RetainedFileCountLimit} log files");

    IEnumerable<FileInfo> toBeDeletedLogFiles = allLogFiles
       .OrderByDescending(x => x.CreationTime)
       .Skip(SerilogLogging.RetainedFileCountLimit);

    foreach (FileInfo file in toBeDeletedLogFiles)
    {
        try
        {
            file.Delete();
            Log.Information("Deleted old log file: {FileName}", file.Name);
        }
        catch (Exception ex)
        {
            Log.Error(ex, "Failed to delete old log file: {FileName}", file.Name);
        }
    }
}
