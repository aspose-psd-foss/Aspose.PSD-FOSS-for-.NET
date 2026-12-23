using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.ImageOptions;
using NUnit.Framework;
using System;
using System.IO;

namespace Aspose.PSD.FOSS.Tests
{
    /// <summary>
    /// Checks whether a PSD or PSB contains a saved image that FOSS can export to PNG.
    /// A document can still load and save normally when its composite cannot be exported.
    /// </summary>
    public sealed class CompositeValidationTests : PsdTestFixtureBase
    {
        // The hdrt and hdra blocks from Color Mode Data of a 1x1 RGB32 PSD saved by Photoshop 2025.
        private const string Rgb32ColorModeDataBase64 =
            "aGRydAAAAAM+a4UfAAAAAgAAAAcATABpAG4AZQBhAHIAAAACAAIAAAAAAP8A/wEBAAAAAAAAAABBgAAA" +
            "AAAAAQAAAAA/gAAAaGRyYQAAAAYAAAAAQaAAAEHwAAAAAAAAAAAAAD+AAAAAAAAAAAA=";

        /// <summary>
        /// Exports a three-channel RGB image with 8 bits per channel and Raw or RLE compression.
        /// The output must start with the PNG signature even when the document omits the Version Info resource.
        /// </summary>
        /// <param name="fileName">The PSD or PSB to validate before export.</param>
        [TestCase("composite-raw.psd")]
        [TestCase("composite-rle.psd")]
        [TestCase("composite-raw.psb")]
        [TestCase("composite-rle.psb")]
        [TestCase("test.psd")]
        [TestCase("layered.psb")]
        public void Save_SupportedComposite_WritesPng(string fileName)
        {
            using Image image = Image.Load(GetTestDataPath(fileName));
            using var png = new PngOptions();
            using var output = new MemoryStream();
            image.Save(output, png);
            Assert.That(output.GetBuffer().AsSpan(0, 8).ToArray(), Is.EqualTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
        }

        /// <summary>
        /// Checks the complete Version Info resource (1057) in a one-pixel document.
        /// Its fifth byte marks the saved image as available, so PNG export must finish without throwing.
        /// </summary>
        /// <param name="version">The file format version, 1 for PSD or 2 for PSB.</param>
        [TestCase(PsdHeader.PsdVersion)]
        [TestCase(PsdHeader.PsbVersion)]
        public void Save_WithMergedDataFlag_AcceptsComposite(ushort version)
        {
            using var source = new MemoryStream(BuildDocument(version, versionInfo: BuildVersionInfo(true)));
            using Image image = Image.Load(source);
            using var png = new PngOptions();
            var resources = ((PsdImage)image).ParsedResources;
            Assert.That(resources, Has.Length.EqualTo(1));
            Assert.That(resources[0].ResourceId, Is.EqualTo(1057));
            Assert.That(resources[0].Data, Is.EqualTo(new byte[]
            {
                0, 0, 0, 1, 1, // Version and merged data flag
                0, 0, 0, 0, 0, 0, 0, 0, // Empty Unicode names
                0, 0, 0, 1 // File version
            }));
            Assert.DoesNotThrow(() => image.Save(Stream.Null, png));
        }

        /// <summary>
        /// Sets the Version Info flag to false but keeps the pixel bytes in the file.
        /// PNG export must throw InvalidOperationException because the document marks those pixels as unavailable.
        /// </summary>
        /// <param name="version">The file format version, 1 for PSD or 2 for PSB.</param>
        [TestCase(PsdHeader.PsdVersion)]
        [TestCase(PsdHeader.PsbVersion)]
        public void Save_FalseMergedDataFlag_RejectsComposite(ushort version)
        {
            AssertExportFails<InvalidOperationException>(BuildDocument(version, versionInfo: BuildVersionInfo(false)));
        }

        /// <summary>
        /// Loads a document whose Version Info resource ends before the flag that indicates a saved image.
        /// PNG export must throw InvalidDataException without reading past the end of the resource.
        /// </summary>
        /// <param name="length">The number of resource bytes available before export.</param>
        [TestCase(0)]
        [TestCase(3)]
        [TestCase(4)]
        public void Save_TruncatedVersionInfo_RejectsComposite(int length)
        {
            AssertExportFails<InvalidDataException>(BuildDocument(versionInfo: new byte[length]));
        }

        /// <summary>
        /// Leaves the Image Data section empty after the compression code. PNG export must throw
        /// InvalidOperationException even if Version Info says a saved image is present.
        /// </summary>
        /// <param name="includeFlag">True to include a positive flag, false to omit Version Info entirely.</param>
        [TestCase(false)]
        [TestCase(true)]
        public void Save_EmptyPayload_RejectsComposite(bool includeFlag)
        {
            byte[]? info = includeFlag ? BuildVersionInfo(true) : null;
            AssertExportFails<InvalidOperationException>(BuildDocument(versionInfo: info, payload: Array.Empty<byte>()));
        }

        /// <summary>
        /// Tries to export a document with an unsupported color mode, bit depth or channel count.
        /// The NotSupportedException message must identify the value that prevented export.
        /// </summary>
        /// <param name="mode">The color mode declared in the document.</param>
        /// <param name="depth">The number of bits per channel.</param>
        /// <param name="channels">The number of image channels.</param>
        /// <param name="reason">The value expected in the error message.</param>
        [TestCase(ColorModes.Grayscale, 8, 1, "Grayscale")]
        [TestCase(ColorModes.Rgb, 16, 3, "16")]
        [TestCase(ColorModes.Rgb, 8, 4, "4 channels")]
        [TestCase(ColorModes.Rgb, 8, 2, "2 channels")]
        public void Save_UnsupportedHeader_ReportsReason(ColorModes mode, int depth, int channels, string reason)
        {
            AssertExportFails<NotSupportedException>(BuildDocument(mode: mode, depth: (ushort)depth, channels: (ushort)channels), reason);
        }

        /// <summary>
        /// Changing the header does not convert the stored composite.
        /// </summary>
        [TestCase(PsdHeader.PsdVersion, ColorModes.Lab, ColorModes.Rgb)]
        [TestCase(PsdHeader.PsbVersion, ColorModes.Lab, ColorModes.Rgb)]
        [TestCase(PsdHeader.PsdVersion, ColorModes.Rgb, ColorModes.Lab)]
        [TestCase(PsdHeader.PsbVersion, ColorModes.Rgb, ColorModes.Lab)]
        public void Save_ChangedColorMode_RejectsPngAndPreservesHeaderEdit(
            ushort version, ColorModes originalMode, ColorModes currentMode)
        {
            using var source = new MemoryStream(BuildDocument(version, mode: originalMode));
            using var image = PsdImage.Load(source);
            image.ColorMode = currentMode;

            AssertExportFails<NotSupportedException>(image, "Lab", BuildDocument(version, mode: currentMode));
        }

        /// <summary>
        /// Checks that loading a 32-bit RGB document preserves the HDR settings saved by Photoshop.
        /// PNG export must throw NotSupportedException and identify the 32-bit channel depth.
        /// </summary>
        [Test]
        public void Save_Rgb32WithHdrData_ReportsUnsupportedDepth()
        {
            byte[] document = BuildDocument(depth: 32);
            using var source = new MemoryStream(document);
            using Image image = Image.Load(source);
            Assert.That(((PsdImage)image).ParsedColorData.RawData, Is.EqualTo(Convert.FromBase64String(Rgb32ColorModeDataBase64)));
            AssertExportFails<NotSupportedException>(document, "32");
        }

        /// <summary>
        /// Loads a PSD whose saved image uses ZIP compression. PNG export must throw
        /// NotSupportedException and name the exact ZIP method so the two variants can be distinguished.
        /// </summary>
        /// <param name="compression">The ZIP method stored in the Image Data section.</param>
        [TestCase(CompressionMethod.ZipWithoutPrediction)]
        [TestCase(CompressionMethod.ZipWithPrediction)]
        public void Save_ZipComposite_ReportsCompression(CompressionMethod compression)
        {
            AssertExportFails<NotSupportedException>(CompositeFixtureTests.BuildZipComposite(compression), compression.ToString());
        }

        /// <summary>
        /// Loads a document with an unknown compression code. PNG export must throw
        /// NotSupportedException and include the original code (42) in the message.
        /// </summary>
        [Test]
        public void Save_UnknownCompression_ReportsStoredCode()
        {
            AssertExportFails<NotSupportedException>(BuildDocument(compression: (CompressionMethod)42), "42");
        }

        /// <summary>
        /// Checks that a failed PNG export creates no file and leaves the stream contents and position unchanged.
        /// Then saves the PSD or PSB and compares every byte with the original document.
        /// </summary>
        /// <typeparam name="T">The expected exception type.</typeparam>
        /// <param name="document">The PSD or PSB bytes to load.</param>
        /// <param name="reason">Optional text expected in both exception messages.</param>
        private void AssertExportFails<T>(byte[] document, string? reason = null) where T : Exception
        {
            using var source = new MemoryStream(document);
            using Image image = Image.Load(source);
            AssertExportFails<T>(image, reason, document);
        }

        /// <summary>
        /// Checks both PNG destinations and the exact document bytes after a failed export.
        /// </summary>
        private void AssertExportFails<T>(Image image, string? reason, byte[] expectedDocument) where T : Exception
        {
            using var png = new PngOptions();
            using var destination = new MemoryStream();
            destination.WriteByte(42);
            string path = Path.Combine(_testDir, Path.GetRandomFileName());

            var fileError = Assert.Throws<T>(() => image.Save(path, png));
            var streamError = Assert.Throws<T>(() => image.Save(destination, png, image.Bounds));
            if (reason != null)
            {
                Assert.That(fileError!.Message, Does.Contain(reason));
                Assert.That(streamError!.Message, Does.Contain(reason));
            }

            Assert.That(File.Exists(path), Is.False);
            Assert.That(destination.Position, Is.EqualTo(1));
            Assert.That(destination.ToArray(), Is.EqualTo(new byte[] { 42 }));

            using var saved = new MemoryStream();
            image.Save(saved);
            Assert.That(saved.ToArray(), Is.EqualTo(expectedDocument));
        }

        /// <summary>
        /// Builds resource 1057 with the saved image flag immediately after the four-byte version.
        /// The two empty names and the file version complete the resource.
        /// </summary>
        /// <param name="hasRealMergedData">Whether the document declares a saved composite.</param>
        /// <returns>The bytes of resource 1057 without the resource header or padding.</returns>
        private static byte[] BuildVersionInfo(bool hasRealMergedData)
        {
            using var stream = new MemoryStream();
            using var writer = new BigEndianWriter(stream, leaveOpen: true);
            writer.Write(1); // Resource version
            writer.Write((byte)(hasRealMergedData ? 1 : 0));
            writer.Write(0); // Writer name length in UTF-16 code units
            writer.Write(0); // Reader name length in UTF-16 code units
            writer.Write(1); // File version
            return stream.ToArray();
        }

        /// <summary>
        /// Builds a one-pixel PSD or PSB in memory. Tests can change the header, Version Info or pixel bytes
        /// independently to check which part of the document prevents PNG export.
        /// </summary>
        /// <param name="version">The file version that determines the layer and mask section length field size.</param>
        /// <param name="versionInfo">Resource 1057 bytes, or null to omit the resource.</param>
        /// <param name="payload">Bytes after the compression field, or null for a zero-filled pixel.</param>
        /// <param name="mode">The color mode declared in the header.</param>
        /// <param name="depth">The number of bits per channel.</param>
        /// <param name="channels">The number of channels declared in the header.</param>
        /// <param name="compression">The compression code written before the supplied payload.</param>
        /// <returns>The complete document bytes.</returns>
        private static byte[] BuildDocument(ushort version = PsdHeader.PsdVersion, byte[]? versionInfo = null,
            byte[]? payload = null, ColorModes mode = ColorModes.Rgb, ushort depth = 8, ushort channels = 3,
            CompressionMethod compression = CompressionMethod.Raw)
        {
            using var stream = new MemoryStream();
            using var writer = new BigEndianWriter(stream, leaveOpen: true);
            writer.Write(BuildHeaderBytes(version, channels, bitDepth: depth, colorMode: mode));
            byte[] colorData = mode == ColorModes.Rgb && depth == 32
                ? Convert.FromBase64String(Rgb32ColorModeDataBase64)
                : Array.Empty<byte>();
            writer.Write(BuildColorDataSection(colorData));
            byte[] resources = versionInfo == null ? Array.Empty<byte>() : BuildResourcesPayload((1057, "", versionInfo));
            writer.Write(resources.Length);
            writer.Write(resources);
            if (version == PsdHeader.PsbVersion)
            {
                writer.Write(0L);
            }
            else
            {
                writer.Write(0);
            }

            writer.Write(BuildImageDataSection(compression, payload ?? new byte[channels * depth / 8]));
            return stream.ToArray();
        }
    }
}
