using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.ImageOptions;
using NUnit.Framework;
using System;
using System.IO;

namespace Aspose.PSD.FOSS.Tests
{
    /// <summary>
    /// Checks how the reader combines separate red, green and blue values into pixels.
    /// Also checks how export handles missing or extra bytes in an uncompressed PSD or PSB.
    /// </summary>
    public sealed class RawCompositeTests : PsdTestFixtureBase
    {
        /// <summary>
        /// Checks that PNG export succeeds even when extra bytes follow the three color channels.
        /// Then reads the source rows from bottom to top and checks each pixel against its expected RGB color.
        /// Bytes after the blue channel must have no effect on the colors and must survive an ordinary save.
        /// </summary>
        /// <param name="fileName">The RGB8 fixture with known pixel values.</param>
        /// <param name="trailingLength">The number of bytes appended after the blue plane.</param>
        [TestCase("composite-raw.psd", 0)]
        [TestCase("composite-raw.psd", 1)]
        [TestCase("composite-raw.psd", 6)]
        [TestCase("composite-raw.psb", 0)]
        [TestCase("composite-raw.psb", 1)]
        [TestCase("composite-raw.psb", 6)]
        public void ReadRow_MatchesExpectedPixelsAndPreservesDocument(string fileName, int trailingLength)
        {
            byte[] document = File.ReadAllBytes(GetTestDataPath(fileName));
            int originalLength = document.Length;
            Array.Resize(ref document, originalLength + trailingLength);
            document.AsSpan(originalLength).Fill(0xAB);
            using var source = new MemoryStream(document, writable: false);
            using var image = (PsdImage)Image.Load(source);
            using var png = new PngOptions();
            image.Save(Stream.Null, png);
            var row = new byte[image.Width * 3];

            for (int y = image.Height - 1; y >= 0; y--)
            {
                RawCompositeReader.ReadRow(image, y, row);
                for (int x = 0; x < image.Width; x++)
                {
                    var pixel = (row[3 * x], row[3 * x + 1], row[3 * x + 2]);
                    Assert.That(pixel, Is.EqualTo(CompositeFixtureTests.ExpectedPixels[y, x]), $"Pixel ({x}, {y})");
                }
            }

            using var saved = new MemoryStream();
            image.Save(saved);
            Assert.That(saved.ToArray(), Is.EqualTo(document));
        }

        /// <summary>
        /// Requests a row above the image, a row below it and a valid row with a buffer one byte too short.
        /// Each call must throw an exception and leave the buffer unchanged.
        /// </summary>
        /// <param name="fileName">The PSD or PSB with uncompressed RGB data.</param>
        [TestCase("composite-raw.psd")]
        [TestCase("composite-raw.psb")]
        public void ReadRow_InvalidArguments_LeaveBufferUnchanged(string fileName)
        {
            using var image = (PsdImage)Image.Load(GetTestDataPath(fileName));
            var row = new byte[image.Width * 3];
            Assert.Throws<ArgumentOutOfRangeException>(() => RawCompositeReader.ReadRow(image, -1, row));
            Assert.Throws<ArgumentOutOfRangeException>(() => RawCompositeReader.ReadRow(image, image.Height, row));
            Assert.Throws<ArgumentException>(() => RawCompositeReader.ReadRow(image, 0, row.AsSpan(0, row.Length - 1)));
            Assert.That(row, Is.All.Zero);
        }

        /// <summary>
        /// Tests a missing byte and large canvas sizes that would overflow a 32-bit size calculation.
        /// Exporting the whole image or just one pixel must throw InvalidDataException before writing anything.
        /// Saving the original document must still reproduce every byte.
        /// </summary>
        /// <param name="version">The file format version, 1 for PSD or 2 for PSB.</param>
        /// <param name="width">The canvas width in pixels.</param>
        /// <param name="height">The canvas height in pixels.</param>
        /// <param name="length">The actual number of uncompressed pixel bytes in the file.</param>
        [TestCase(PsdHeader.PsdVersion, 3, 2, 17)]
        [TestCase(PsdHeader.PsbVersion, 3, 2, 17)]
        [TestCase(PsdHeader.PsdVersion, 30000, 30000, 3)]
        [TestCase(PsdHeader.PsbVersion, 300000, 300000, 3)]
        [TestCase(PsdHeader.PsbVersion, 15860, 270805, 12)] // Width × height = 2^32 + 4.
        public void Save_InvalidRawLength_RejectsBeforeWriting(ushort version, int width, int height, int length)
        {
            byte[] document = BuildRawDocument(version, width, height, length);
            using var source = new MemoryStream(document);
            using Image image = Image.Load(source);
            using var png = new PngOptions();
            using var destination = new MemoryStream();
            string path = Path.Combine(_testDir, Path.GetRandomFileName());
            var area = new Rectangle(0, 0, 1, 1);

            Assert.Throws<InvalidDataException>(() => image.Save(path, png));
            Assert.Throws<InvalidDataException>(() => image.Save(destination, png, area));
            Assert.That(File.Exists(path), Is.False);
            Assert.That(destination.Length, Is.Zero);

            using var saved = new MemoryStream();
            image.Save(saved);
            Assert.That(saved.ToArray(), Is.EqualTo(document));
        }

        /// <summary>
        /// Builds a PSD or PSB with the requested canvas size and a separate byte count for pixel data.
        /// This lets a test declare a very large image while allocating only a few bytes for its pixels.
        /// </summary>
        /// <param name="version">The PSD or PSB header version.</param>
        /// <param name="width">The declared canvas width.</param>
        /// <param name="height">The declared canvas height.</param>
        /// <param name="length">The number of bytes after the Raw compression field.</param>
        /// <returns>The complete test document.</returns>
        private static byte[] BuildRawDocument(ushort version, int width, int height, int length)
        {
            using var stream = new MemoryStream();
            stream.Write(BuildHeaderBytes(version, width: width, height: height));
            stream.Write(new byte[8]); // Empty color mode data and image resources.
            stream.Write(new byte[version == PsdHeader.PsbVersion ? 8 : 4]); // Layer and mask section length.
            stream.Write(BuildImageDataSection(CompressionMethod.Raw, new byte[length]));
            return stream.ToArray();
        }
    }
}
