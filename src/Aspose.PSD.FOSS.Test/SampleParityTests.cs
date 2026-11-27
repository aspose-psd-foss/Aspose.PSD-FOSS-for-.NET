using NUnit.Framework;
using System;
using System.IO;

namespace Aspose.PSD.FOSS.Tests
{
    /// <summary>
    /// Verifies that paired FOSS and NuGet samples use identical application source.
    /// </summary>
    public sealed class SampleParityTests
    {
        /// <summary>
        /// Checks that a sample pair has byte-for-byte identical entry point source.
        /// </summary>
        /// <param name="sampleName">The shared sample scenario name.</param>
        [TestCase("Basic")]
        [TestCase("Layers")]
        [TestCase("StructuralEditing")]
        [TestCase("Streams")]
        public void ProgramFiles_MatchByteForByte(string sampleName)
        {
            string samplesDirectory = FindSamplesDirectory();
            string fossPath = Path.Combine(samplesDirectory, $"Aspose.PSD.FOSS.Samples.{sampleName}", "Program.cs");
            string nuGetPath = Path.Combine(samplesDirectory, $"Aspose.PSD.NuGet.Samples.{sampleName}", "Program.cs");

            Assert.That(File.Exists(fossPath), Is.True, $"Missing FOSS sample: {fossPath}");
            Assert.That(File.Exists(nuGetPath), Is.True, $"Missing NuGet sample: {nuGetPath}");
            Assert.That(File.ReadAllBytes(nuGetPath), Is.EqualTo(File.ReadAllBytes(fossPath)),
                $"The {sampleName} sample programs must be identical.");
        }

        private static string FindSamplesDirectory()
        {
            DirectoryInfo? directory = new DirectoryInfo(TestContext.CurrentContext.TestDirectory);
            while (directory != null)
            {
                string samplesDirectory = Path.Combine(directory.FullName, "samples");
                if (Directory.Exists(Path.Combine(samplesDirectory, "Aspose.PSD.FOSS.Samples.Basic")))
                {
                    return samplesDirectory;
                }

                directory = directory.Parent;
            }

            throw new DirectoryNotFoundException("Could not locate the repository samples directory from the test output directory.");
        }
    }
}
