using Aspose.PSD.FileFormats.Psd;
using NUnit.Framework;
using System;
using System.IO;

namespace Aspose.PSD.FOSS.Tests
{
    /// <summary>
    /// Checks the 3 × 2 test images used for PNG export. Each file stores the same six colors,
    /// so the tests can compare different file formats and compression methods.
    /// </summary>
    public sealed class CompositeFixtureTests : PsdTestFixtureBase
    {
        /// <summary>
        /// The top row is red, green and blue. The bottom row is yellow, purple and orange.
        /// All 18 channel values are distinct so tests can detect swapped rows, columns or channels.
        /// </summary>
        internal static readonly (byte R, byte G, byte B)[,] ExpectedPixels =
        {
            { (255, 10, 20), (15, 250, 25), (30, 35, 245) },
            { (240, 235, 40), (150, 45, 230), (225, 125, 50) }
        };

        /// <summary>
        /// Checks the canvas size, the three 8-bit RGB channels and the compression of the saved image.
        /// For Raw, checks the number of pixel bytes. For RLE, checks each compressed row length
        /// and whether the file uses two bytes per length in PSD or four in PSB.
        /// </summary>
        /// <param name="fileName">The test document to load.</param>
        /// <param name="version">The file format version, 1 for PSD or 2 for PSB.</param>
        /// <param name="compression">The expected compression of the saved image, independent of layer compression.</param>
        [TestCase("composite-raw.psd", PsdHeader.PsdVersion, CompressionMethod.Raw)]
        [TestCase("composite-raw.psb", PsdHeader.PsbVersion, CompressionMethod.Raw)]
        [TestCase("composite-rle.psd", PsdHeader.PsdVersion, CompressionMethod.RLE)]
        [TestCase("composite-rle.psb", PsdHeader.PsbVersion, CompressionMethod.RLE)]
        // ZIP in these files applies to the layer channels only.
        [TestCase("composite-zip.psd", PsdHeader.PsdVersion, CompressionMethod.Raw)]
        [TestCase("composite-zip-prediction.psd", PsdHeader.PsdVersion, CompressionMethod.Raw)]
        public void Load_CompositeFixture_HasExpectedImageData(string fileName, ushort version, CompressionMethod compression)
        {
            using Image image = Image.Load(GetTestDataPath(fileName));
            var psd = (PsdImage)image;

            Assert.That(psd.Header.Version, Is.EqualTo(version));
            Assert.That(psd.Width, Is.EqualTo(ExpectedPixels.GetLength(1)));
            Assert.That(psd.Height, Is.EqualTo(ExpectedPixels.GetLength(0)));
            Assert.That(psd.ColorMode, Is.EqualTo(ColorModes.Rgb));
            Assert.That(psd.ChannelsCount, Is.EqualTo(3));
            Assert.That(psd.BitsPerChannel, Is.EqualTo(8));
            Assert.That(psd.Compression, Is.EqualTo(compression));
            Assert.That(psd.UsesPrediction, Is.False);

            var data = psd.ImageDataInfo;
            if (compression == CompressionMethod.Raw)
            {
                Assert.That(data.CompressedPayloadLength, Is.EqualTo(3 * ExpectedPixels.Length));
            }
            else if (compression == CompressionMethod.RLE)
            {
                Assert.That(data.RowLengthFieldSize, Is.EqualTo(version == PsdHeader.PsdVersion ? 2 : 4));
                // R1 and B0 each use two literal packets instead of one.
                Assert.That(data.RowByteCounts, Is.EqualTo(new uint[] { 4, 5, 4, 4, 5, 4 }));
                Assert.That(data.CompressedPayloadLength, Is.EqualTo(26));
            }
        }

        /// <summary>
        /// Loads a PSD with ZIP compression in the final Image Data section. Checks that the reader
        /// reports the correct compression method, byte count and use of prediction.
        /// </summary>
        /// <param name="compression">ZIP with or without prediction.</param>
        [TestCase(CompressionMethod.ZipWithoutPrediction)]
        [TestCase(CompressionMethod.ZipWithPrediction)]
        public void Load_SyntheticZipComposite_ReportsCompression(CompressionMethod compression)
        {
            using var stream = new MemoryStream(BuildZipComposite(compression));
            using Image image = Image.Load(stream);
            var psd = (PsdImage)image;

            Assert.That(psd.Compression, Is.EqualTo(compression));
            Assert.That(psd.ImageDataInfo.Kind, Is.EqualTo(ImageDataKind.Zip));
            Assert.That(psd.ImageDataInfo.CompressedPayloadLength, Is.EqualTo(27));
            Assert.That(psd.UsesPrediction, Is.EqualTo(compression == CompressionMethod.ZipWithPrediction));
        }

        /// <summary>
        /// Builds a PSD in memory with ZIP compression applied to the saved image itself.
        /// Photoshop 2025 rejected these files, so they are used only to test how FOSS handles ZIP.
        /// </summary>
        /// <param name="compression">The ZIP method used to encode the six known colors.</param>
        /// <returns>The complete PSD file as a byte array.</returns>
        internal static byte[] BuildZipComposite(CompressionMethod compression)
        {
            // Zlib streams for ExpectedPixels in planar order, with or without row deltas.
            string payload = compression switch
            {
                CompressionMethod.ZipWithoutPrediction => "eJz7zy/3YdpDrl/Kr3VrRSS/ajwzAgBXeQiy",
                CompressionMethod.ZipWithPrediction => "eJz7L8D/YZk31wfN104BIqx3NPb5AABOGQfH",
                _ => throw new ArgumentOutOfRangeException(nameof(compression))
            };

            using var stream = new MemoryStream();
            stream.Write(BuildHeaderBytes(PsdHeader.PsdVersion, width: 3, height: 2));
            stream.Write(new byte[12]); // Empty color data, resources and layer/mask sections.
            stream.Write(BuildImageDataSection(compression, Convert.FromBase64String(payload)));
            return stream.ToArray();
        }

        /// <summary>
        /// Reads the last 18 bytes of each test file directly. The six red values must come first,
        /// followed by the six green values and then the six blue values in the same pixel order.
        /// </summary>
        /// <param name="fileName">The PSD or PSB with an uncompressed composite.</param>
        [TestCase("composite-raw.psd")]
        [TestCase("composite-raw.psb")]
        [TestCase("composite-zip.psd")]
        [TestCase("composite-zip-prediction.psd")]
        public void RawFixture_MatchesExpectedPixels(string fileName)
        {
            using var stream = File.OpenRead(GetTestDataPath(fileName));
            stream.Seek(-3 * ExpectedPixels.Length, SeekOrigin.End);
            foreach (var pixel in ExpectedPixels) Assert.That(stream.ReadByte(), Is.EqualTo(pixel.R));
            foreach (var pixel in ExpectedPixels) Assert.That(stream.ReadByte(), Is.EqualTo(pixel.G));
            foreach (var pixel in ExpectedPixels) Assert.That(stream.ReadByte(), Is.EqualTo(pixel.B));
        }
    }
}
