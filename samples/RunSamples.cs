#:property ImportDirectoryBuildTargets=false

// Run from the repository root with: dotnet run --file samples/RunSamples.cs
using System.Diagnostics;

#if DEBUG
const string configuration = "Debug";
#else
const string configuration = "Release";
#endif

string samples = (string)AppContext.GetData("EntryPointFileDirectoryPath")!;
string[] projects = Directory.GetDirectories(samples, "Aspose.PSD.Samples.*");
if (projects.Length == 0)
{
    Console.Error.WriteLine($"No sample projects found in {samples}.");
    return 1;
}

Array.Sort(projects, StringComparer.Ordinal);
var failures = new List<string>();
foreach (string project in projects)
{
    foreach (string library in new[] { "FOSS", "NuGet" })
    {
        string label = $"{Path.GetFileName(project)} / {library} / {configuration}";
        Console.WriteLine($"\n=== {label} ===");
        var start = new ProcessStartInfo("dotnet")
        {
            UseShellExecute = false,
            ArgumentList = { "run", "--project", project, "-c", configuration, $"-p:PsdLibrary={library}" }
        };
        start.Environment["ASPOSE_PSD_SAMPLES_NO_OPEN"] = "1";

        using var process = Process.Start(start)!;
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            failures.Add(label);
        }
    }
}

Console.WriteLine($"\nRuns: {projects.Length * 2}, failed: {failures.Count}");
foreach (string failure in failures)
{
    Console.Error.WriteLine($"Failed: {failure}");
}

return failures.Count == 0 ? 0 : 1;
