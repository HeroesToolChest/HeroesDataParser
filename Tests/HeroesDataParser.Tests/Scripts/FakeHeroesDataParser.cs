#:property PublishAot=false
#:property AssemblyName=HeroesDataParser

// Takes the place of HDP in the hdp_auto.cs tests, so that nothing is downloaded. Not compiled with the tests, it is built by ScriptRunner.
// Only the Heroes version and the data extraction are faked, everything else is run by the real HDP.
using System.Diagnostics;

if (args.Contains("--heroes-version"))
{
    Console.WriteLine(Environment.GetEnvironmentVariable("FAKE_HDP_HEROES_VERSION"));
    return 0;
}

if (args[0] is "online" or "game")
{
    CopyDirectory(Environment.GetEnvironmentVariable("FAKE_HDP_EXTRACTION")!, args[Array.IndexOf(args, "-o") + 1]);

    return int.Parse(Environment.GetEnvironmentVariable("FAKE_HDP_EXIT_CODE")!);
}

using Process process = Process.Start(Environment.GetEnvironmentVariable("FAKE_HDP_REAL_PATH")!, args);
process.WaitForExit();

return process.ExitCode;

static void CopyDirectory(string source, string destination)
{
    Directory.CreateDirectory(destination);

    foreach (string file in Directory.GetFiles(source))
        File.Copy(file, Path.Combine(destination, Path.GetFileName(file)));

    foreach (string directory in Directory.GetDirectories(source))
        CopyDirectory(directory, Path.Combine(destination, Path.GetFileName(directory)));
}
