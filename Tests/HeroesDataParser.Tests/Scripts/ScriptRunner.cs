using System.Diagnostics;
using System.Text;

namespace HeroesDataParser.Scripts.Tests;

// runs the scripts of the scripts directory, which are copied to the output directory of the tests
internal static class ScriptRunner
{
    public const string HdpAuto = "hdp_auto.cs";
    public const string CreateFull = "heroesdata_create_full.cs";
    public const string CreatePatch = "heroesdata_create_patch.cs";

    // the scripts are compiled by their first run, so it is done once, before the tests run them at the same time
    private static readonly Lazy<Task> _prepare = new(Prepare);

    // has the fake HDP, as hdp_auto.cs runs the HDP that is in the current directory
    private static string ScriptsDirectory => Path.Join(AppContext.BaseDirectory, "scripts");

    // has the real HDP
    private static string HdpDirectory => AppContext.BaseDirectory;

    public static async Task<ScriptResult> RunHdpAuto(ScriptTestFiles files, string jsonCreate, string heroesVersion, int extractionExitCode = 0)
    {
        await _prepare.Value;

        Dictionary<string, string> environment = new()
        {
            ["FAKE_HDP_HEROES_VERSION"] = heroesVersion,
            ["FAKE_HDP_EXTRACTION"] = files.ExtractionDirectory,
            ["FAKE_HDP_EXIT_CODE"] = extractionExitCode.ToString(),
            ["FAKE_HDP_REAL_PATH"] = Path.Join(HdpDirectory, OperatingSystem.IsWindows() ? "HeroesDataParser.exe" : "HeroesDataParser"),
        };

        return await RunScript(HdpAuto, ScriptsDirectory, ["online", files.OutputDirectory, files.HeroesDataDirectory, files.HeroesImagesDirectory, jsonCreate, "false", "false", string.Empty], files, environment);
    }

    // creates the version from the extraction
    public static async Task<ScriptResult> RunCreate(string scriptName, ScriptTestFiles files, string heroesVersion)
    {
        await _prepare.Value;

        return await RunScript(scriptName, HdpDirectory, [files.ExtractionDirectory, files.HeroesDataDirectory, heroesVersion, "false"], files, []);
    }

    private static async Task Prepare()
    {
        ScriptResult fakeResult = await RunDotnet(["build", Path.Join(ScriptsDirectory, "FakeHeroesDataParser.cs"), "-o", ScriptsDirectory], ScriptsDirectory, []);
        fakeResult.ExitCode.Should().Be(0, fakeResult.Output);

        // without arguments, only the usage is shown
        ScriptResult[] results = await Task.WhenAll(new[] { HdpAuto, CreateFull, CreatePatch }
            .Select(x => RunDotnet(["run", "--file", Path.Join(ScriptsDirectory, x)], ScriptsDirectory, [])));

        results.Should().AllSatisfy(x => x.Output.Should().Contain("Usage: "));
    }

    private static Task<ScriptResult> RunScript(string scriptName, string workingDirectory, string[] arguments, ScriptTestFiles files, Dictionary<string, string> environment)
    {
        // for the logs of HDP
        environment["HEROESDATAPARSER_DATA_DIR"] = files.HdpDataDirectory;

        return RunDotnet(["run", "--file", Path.Join(ScriptsDirectory, scriptName), "--", .. arguments], workingDirectory, environment);
    }

    private static async Task<ScriptResult> RunDotnet(string[] arguments, string workingDirectory, Dictionary<string, string> environment)
    {
        ProcessStartInfo startInfo = new("dotnet", arguments)
        {
            WorkingDirectory = workingDirectory,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true,
        };

        foreach (KeyValuePair<string, string> variable in environment)
            startInfo.Environment[variable.Key] = variable.Value;

        StringBuilder output = new();

        using Process process = new() { StartInfo = startInfo };
        process.OutputDataReceived += (_, e) => AppendLine(e.Data);
        process.ErrorDataReceived += (_, e) => AppendLine(e.Data);

        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();

        await process.WaitForExitAsync();

        return new ScriptResult(process.ExitCode, output.ToString());

        void AppendLine(string? line)
        {
            lock (output)
            {
                output.AppendLine(line);
            }
        }
    }
}
