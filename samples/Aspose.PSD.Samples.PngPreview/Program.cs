using Aspose.PSD;
using Aspose.PSD.FOSS.Samples.Common;
using Aspose.PSD.ImageOptions;

namespace Aspose.PSD.Samples.PngPreview;

/// <summary>
/// Shows how to export a full-size PNG preview of a PSD or PSB document.
/// </summary>
internal static class Program
{
    /// <summary>
    /// Exports both layered.psb and test.psd when started without arguments.
    /// With an input path, exports only that document.
    /// </summary>
    /// <param name="args">Optional input PSD or PSB path followed by the output PNG path.</param>
    private static void Main(string[] args)
    {
        string projectName = typeof(Program).Assembly.GetName().Name!;
        string[] inputs = args.Length == 0
            ? new[] { SamplePathHelper.GetFixturePath("layered.psb"), SamplePathHelper.GetFixturePath("test.psd") }
            : new[] { Path.GetFullPath(args[0]) };

        string? firstOutput = null;
        foreach (string inputPath in inputs)
        {
            if (!File.Exists(inputPath))
            {
                Console.Error.WriteLine($"File not found: {inputPath}");
                Environment.ExitCode = 1;
                return;
            }

            string defaultName = args.Length == 0
                ? $"{projectName}-{Path.GetFileName(inputPath)}.png"
                : $"{projectName}.png";
            string outputPath = SamplePathHelper.ResolveOutputPath(args, 1, defaultName);
            if (string.Equals(inputPath, outputPath, StringComparison.OrdinalIgnoreCase))
            {
                Console.Error.WriteLine("Choose a different path for the PNG to keep the source document intact.");
                Environment.ExitCode = 1;
                return;
            }

            ExportPreview(inputPath, outputPath);
            firstOutput ??= outputPath;
        }

        if (args.Length < 2 && firstOutput != null)
        {
            SampleOutputHelper.OpenOutputFolder(firstOutput);
        }
    }

    /// <summary>
    /// Saves the whole canvas as a PNG. FOSS uses the saved RGB8 composite,
    /// so later layer edits do not appear in the preview.
    /// </summary>
    /// <param name="inputPath">The PSD or PSB to load.</param>
    /// <param name="outputPath">The destination PNG file.</param>
    private static void ExportPreview(string inputPath, string outputPath)
    {
        using Image image = Image.Load(inputPath);
        using var options = new PngOptions();
        image.Save(outputPath, options);
        Console.WriteLine($"Saved {image.Width} × {image.Height} PNG to {outputPath}");
    }
}
