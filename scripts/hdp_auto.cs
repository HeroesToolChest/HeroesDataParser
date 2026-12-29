#!/usr/bin/env -S dotnet --

#:property PublishAot=false

using System.Diagnostics;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

const string VersionFile = ".version.json";
const string CreateFullScript = "heroesdata_create_full.cs";
const string CreatePatchScript = "heroesdata_create_patch.cs";

if (args.Length < 8)
{
    Console.Error.WriteLine("Usage: <installed_heroes_directory> <output_directory> <heroesdata_directory> <heroesimages_directory> <json_create> <use_ptr> <use_tool> <hdp_root_options>");
    return 1;
}

string installedHeroesDirectory = args[0]; // 'online' or a Heroes of the Storm installation directory
string outputDirectory = args[1]; // Output directory for the new generated files from HPD
string heroesdataDirectory = args[2]; // the subdirectory in the heroes-data2 repo (heroesdata)
string heroesimagesDirectory = args[3]; // the subdirectory for heroes-images repo (heroesimages)
string jsonCreate = args[4]; // 'full' or 'patch'; what are we creating
bool usePtr = args[5] == "true" || args[5] == "True" || args[5] == "1"; // download from ptr server instead of live
bool useTool = args[6] == "true" || args[6] == "True" || args[6] == "1"; // whether to use the hdp global tool or not
string hdpRootOptions = args[7]; // overrides hdp root options (no -o)

bool isOnline = installedHeroesDirectory.Equals("online", StringComparison.CurrentCultureIgnoreCase);

if (!isOnline && !Directory.Exists(installedHeroesDirectory))
{
    Console.WriteLine("Error: The specified Heroes of the Storm installation directory does not exist.");
    return 1;
}

if (!Directory.Exists(heroesdataDirectory))
{
    Console.WriteLine("Error: The specified heroesdata directory does not exist.");
    return 1;
}

if (!Directory.Exists(heroesimagesDirectory))
{
    Console.WriteLine("Error: The specified heroesimages directory does not exist.");
    return 1;
}

if (jsonCreate != "full" && jsonCreate != "patch")
{
    Console.WriteLine("Error: The json_create argument must be either 'full' or 'patch'.");
    return 1;
}

// get the Heroes of the Storm version using HDP
Console.Write("Heroes of the Storm version: ");

string hotsVersion;
int versionExitCode;
if (isOnline)
    (hotsVersion, versionExitCode) = await ExecuteHDP($"online --heroes-version{(usePtr ? " --download-ptr" : string.Empty)}");
else
    (hotsVersion, versionExitCode) = await ExecuteHDP($"game -s \"{installedHeroesDirectory}\" --heroes-version");

if (versionExitCode != 0)
{
    Console.WriteLine($"Error: HDP failed to get the Heroes of the Storm version (exit code {versionExitCode}).");
    return versionExitCode;
}

hotsVersion = hotsVersion.TrimEnd('\r', '\n');

if (hotsVersion == "unknown")
{
    Console.WriteLine("Error: Could not determine the Heroes of the Storm version.");
    return 1;
}

// checked before the extraction, since the extraction takes a while
if (jsonCreate == "patch")
{
    int exitCode = await ExecuteScript(CreatePatchScript, outputDirectory, heroesdataDirectory, hotsVersion, args[6], "true");
    if (exitCode != 0)
        return exitCode;
}

string outputHeroesVersionDirectory = Path.Combine(outputDirectory, $"heroes_{hotsVersion}"); // subdirectory for the output
string versionFile = Path.Combine(heroesdataDirectory, VersionFile);

if (Directory.Exists(outputHeroesVersionDirectory))
{
    Console.WriteLine($"Error: '{outputHeroesVersionDirectory}' already exists");
    return 1;
}

Directory.CreateDirectory(outputHeroesVersionDirectory);
Console.WriteLine($"Created subdirectory for output: '{outputHeroesVersionDirectory}'");

JsonNode versionJsonNode = JsonNode.Parse(File.ReadAllText(versionFile))!;

string latestDirectory = versionJsonNode["latest"]!.GetValue<string>();
string lastestFullDirectory = versionJsonNode["latest-full"]!.GetValue<string>();

Console.WriteLine($"Latest version directory: {latestDirectory}");
Console.WriteLine($"Latest full version directory: {lastestFullDirectory}");

// in heroesdata directory create the verison subdirectory
string heroesdataVersionDirectory = Path.Combine(heroesdataDirectory, hotsVersion);
if (Directory.Exists(heroesdataVersionDirectory))
{
    Console.WriteLine($"Error: '{heroesdataVersionDirectory}' already exists");
    return 1;
}
Directory.CreateDirectory(heroesdataVersionDirectory);
Console.WriteLine($"Created heroesdata version directory: {heroesdataVersionDirectory}");

Console.WriteLine();

// execution of root hdp command for data extraction
string otherOptions;
if (!string.IsNullOrWhiteSpace(hdpRootOptions))
    otherOptions = $"{hdpRootOptions} -o \"{outputHeroesVersionDirectory}\"";
else
    otherOptions = $"-e all:i -l all --gs-replace-constant-vars --gs-replace-style-vars --gs-preserve-constant-vars --gs-preserve-style-vars --localized-text extract -o \"{outputHeroesVersionDirectory}\"";

int hdpExitCode;
if (isOnline)
    hdpExitCode = await ExecuteHDPNoCapture($"online{(usePtr ? " --download-ptr" : string.Empty)} {otherOptions}");
else
    hdpExitCode = await ExecuteHDPNoCapture($"game -s \"{installedHeroesDirectory}\" {otherOptions}");

// 2 is a finished extraction with some data items or images missing, any other is a failure
bool hasHdpWarnings = hdpExitCode == 2;

if (hasHdpWarnings)
{
    Console.WriteLine("Warning: HDP data extraction finished, but some data items or images are missing. Continuing.");
}
else if (hdpExitCode != 0)
{
    Console.WriteLine($"Error: HDP data extraction failed (exit code {hdpExitCode}). The heroesdata version file and images were not updated.");
    Console.WriteLine("Delete these directories before running again:");
    Console.WriteLine($"- {outputHeroesVersionDirectory}");
    Console.WriteLine($"- {heroesdataVersionDirectory}");
    return hdpExitCode;
}

if (jsonCreate == "full")
{
    int exitCode = await ExecuteScript(CreateFullScript, outputHeroesVersionDirectory, heroesdataDirectory, hotsVersion, args[6]);
    if (exitCode != 0)
        return exitCode;
}
else if (jsonCreate == "patch")
{
    int exitCode = await ExecuteScript(CreatePatchScript, outputHeroesVersionDirectory, heroesdataDirectory, hotsVersion, args[6]);
    if (exitCode != 0)
        return exitCode;
}

// update the version file with the new version
versionJsonNode["date"] = DateTimeOffset.UtcNow.ToString("O");
versionJsonNode["latest"] = hotsVersion;
versionJsonNode["versions"]!.AsArray().Add(hotsVersion);
if (jsonCreate == "full")
    versionJsonNode["latest-full"] = hotsVersion;

await File.WriteAllTextAsync(versionFile, versionJsonNode.ToJsonString(new JsonSerializerOptions
{ 
    WriteIndented = true,
    NewLine = "\n",
    Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,    
}));

Console.WriteLine($"Updated version file: {versionFile}");
Console.WriteLine($"- latest: {versionJsonNode["latest"]!.GetValue<string>()}");
Console.WriteLine($"- latest full: {versionJsonNode["latest-full"]!.GetValue<string>()}");
Console.WriteLine($"- date: {versionJsonNode["date"]!.GetValue<string>()}");

// copy the images to the heroesimages repo
string outputImagesDirectory = Path.Combine(outputHeroesVersionDirectory, "images");
if (Directory.Exists(outputImagesDirectory))
{
    Console.WriteLine($"Copying images to heroesimages repo...");
    MoveDirectory(outputImagesDirectory, heroesimagesDirectory);
    Console.WriteLine($"Copied images to: {heroesimagesDirectory}");
}
else
{
    // the images are not enabled in the root options
    Console.WriteLine($"Warning: '{outputImagesDirectory}' does not exist, no images to copy");
}

if (hasHdpWarnings)
    Console.WriteLine("Hdp auto done, with warnings: some data items or images are missing, see the HDP result summary above.");
else
    Console.WriteLine("Hdp auto done.");

return 0;

async Task<(string Output, int ExitCode)> ExecuteHDP(string arguments)
{
    Process process = new()
    {
        StartInfo = new ProcessStartInfo
        {
            FileName = useTool ? "dotnet" : "./HeroesDataParser",
            Arguments = useTool ? $"heroes-data-parser {arguments}" : arguments,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false,
            CreateNoWindow = true
        }
    };

    return await ProcessCommand(process);
}

async Task<int> ExecuteHDPNoCapture(string arguments)
{
    Process process = new()
    {
        StartInfo = new ProcessStartInfo
        {
            FileName = useTool ? "dotnet" : "./HeroesDataParser",
            Arguments = useTool ? $"heroes-data-parser {arguments}" : arguments,
            RedirectStandardOutput = false,
            RedirectStandardError = false,
            UseShellExecute = false,
            CreateNoWindow = true
        }
    };

    process.Start();
    await process.WaitForExitAsync();

    return process.ExitCode;
}

// runs another script that is in the current directory, using dotnet since only Linux and macOS can start a .cs file
static async Task<int> ExecuteScript(string scriptName, params string[] arguments)
{
    using Process process = Process.Start(new ProcessStartInfo("dotnet", ["run", "--file", scriptName, "--", .. arguments])
    {
        UseShellExecute = false,
        CreateNoWindow = true,
    })!;

    await process.WaitForExitAsync();

    return process.ExitCode;
}

static async Task<(string Output, int ExitCode)> ProcessCommand(Process process)
{
    process.Start();

    string output = await process.StandardOutput.ReadToEndAsync();
    string error = await process.StandardError.ReadToEndAsync();

    await process.WaitForExitAsync();

    if (process.ExitCode != 0)
        Console.Error.Write($"Error: {error}");

    Console.Write(output);

    return (output, process.ExitCode);
}

static void MoveDirectory(string source, string destination)
{
    Directory.CreateDirectory(destination);

    foreach (string file in Directory.GetFiles(source))
    {
        string destFile = Path.Combine(destination, Path.GetFileName(file));
        File.Move(file, destFile, overwrite: true);
    }

    foreach (string dir in Directory.GetDirectories(source))
    {
        string destDir = Path.Combine(destination, Path.GetFileName(dir));
        MoveDirectory(dir, destDir);
    }

    Directory.Delete(source);
}