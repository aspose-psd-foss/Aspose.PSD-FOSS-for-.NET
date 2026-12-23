using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.ImageOptions;
using NUnit.Framework;
using StbImageSharp;
using System;
using System.IO;

namespace Aspose.PSD.FOSS.Tests
{
    /// <summary>
    /// Opens exported PNGs with an independent decoder and checks the colors a viewer would see.
    /// The four small documents store the same six known colors in different formats.
    /// </summary>
    public sealed class PngExportTests : PsdTestFixtureBase
    {
        private static readonly string[] Documents =
        {
            "composite-raw.psd", "composite-rle.psd", "composite-raw.psb", "composite-rle.psb"
        };

        private static readonly Rectangle?[] Areas =
        {
            null, // Call the overload without a rectangle.
            Rectangle.Empty,
            new Rectangle(1, 1, 2, 1), // Purple and orange from the bottom row.
            new Rectangle(-1, 0, 3, 2),
            new Rectangle(0, -1, 3, 2),
            new Rectangle(-1, -1, 5, 4), // A black border on all four sides.
            new Rectangle(2, 1, 2, 2),
            new Rectangle(3, 0, 1, 2),
            new Rectangle(0, 2, 3, 1),
            new Rectangle(-4, -3, 2, 2),
            new Rectangle(int.MaxValue, 0, 2, 1),
            new Rectangle(0, int.MaxValue, 1, 2)
        };

        /// <summary>
        /// Exports the whole canvas or a selected area to a file and to a stream.
        /// Omitting the area and passing Rectangle.Empty must both produce all six pixels.
        /// A crop must keep its requested size and place each color at its original offset
        /// from the top left of the crop. Every pixel outside the canvas must be black.
        /// </summary>
        /// <param name="fileName">The Raw or RLE document containing the reference colors.</param>
        /// <param name="area">The requested rectangle, or null to omit the argument.</param>
        /// <param name="toFile">True to export to a file, false to export to a memory stream.</param>
        [Test]
        public void Save_RequestedArea_MatchesReferencePixels(
            [ValueSource(nameof(Documents))] string fileName,
            [ValueSource(nameof(Areas))] Rectangle? area,
            [Values] bool toFile)
        {
            using Image image = Image.Load(GetTestDataPath(fileName));
            using var options = new PngOptions();
            ImageResult decoded;
            if (toFile)
            {
                string path = Path.Combine(_testDir, TestContext.CurrentContext.Test.ID + ".png");
                if (area.HasValue) image.Save(path, options, area.Value);
                else image.Save(path, options);

                using var file = File.OpenRead(path);
                decoded = ImageResult.FromStream(file);
            }
            else
            {
                decoded = ExportToStream(image, options, area);
            }

            AssertReferencePixels(decoded, area);
        }

        /// <summary>
        /// Appends extra bytes after the last blue sample in a Raw PSD or PSB.
        /// The original PNG must match the six reference colors. Exporting the extended
        /// document must produce exactly the same dimensions and decoded RGB bytes.
        /// </summary>
        /// <param name="fileName">The original three-channel Raw document.</param>
        /// <param name="extraBytes">The number of bytes to add after the saved image.</param>
        [Test]
        public void Save_RawWithTrailingBytes_PreservesPixels(
            [Values("composite-raw.psd", "composite-raw.psb")] string fileName,
            [Values(1, 6)] int extraBytes)
        {
            byte[] document = File.ReadAllBytes(GetTestDataPath(fileName));
            using var options = new PngOptions();
            using var original = new MemoryStream(document, writable: false);
            using Image image = Image.Load(original);
            ImageResult before = ExportToStream(image, options);
            AssertReferencePixels(before, null);

            int length = document.Length;
            Array.Resize(ref document, length + extraBytes);
            document.AsSpan(length).Fill(0xAB);
            using var extended = new MemoryStream(document, writable: false);
            using Image modified = Image.Load(extended);
            ImageResult after = ExportToStream(modified, options);
            AssertSamePixels(before, after);
        }

        /// <summary>
        /// Exports a real layered document and decodes the complete PNG.
        /// The preview must cover the original canvas and contain three bytes for every pixel.
        /// </summary>
        /// <param name="fileName">The PSD or PSB whose saved composite is exported.</param>
        [TestCase("test.psd")]
        [TestCase("layered.psb")]
        public void Save_LayeredDocument_DecodesEntireCanvas(string fileName)
        {
            using Image image = Image.Load(GetTestDataPath(fileName));
            using var options = new PngOptions();
            ImageResult decoded = ExportToStream(image, options);
            Assert.That(decoded.Width, Is.EqualTo(image.Width));
            Assert.That(decoded.Height, Is.EqualTo(image.Height));
            Assert.That(decoded.Comp, Is.EqualTo(ColorComponents.RedGreenBlue));
            Assert.That(decoded.Data, Has.Length.EqualTo(image.Width * image.Height * 3));
        }

        /// <summary>
        /// Exports the same document twice without reloading it. Both PNGs must have
        /// the same dimensions and colors. Saving the document after both exports
        /// must reproduce every byte of the original PSD or PSB.
        /// </summary>
        /// <param name="fileName">The layered document to export without editing.</param>
        [TestCase("test.psd")]
        [TestCase("layered.psb")]
        public void Save_RepeatedPngExport_PreservesPixelsAndDocumentBytes(string fileName)
        {
            byte[] original = File.ReadAllBytes(GetTestDataPath(fileName));
            using var source = new MemoryStream(original, writable: false);
            using Image image = Image.Load(source);
            using var options = new PngOptions();

            ImageResult first = ExportToStream(image, options);
            ImageResult second = ExportToStream(image, options);
            AssertSamePixels(first, second);

            using var saved = new MemoryStream();
            image.Save(saved);
            Assert.That(saved.ToArray(), Is.EqualTo(original));
        }

        /// <summary>
        /// Toggles the first layer's visibility between two PNG exports. Both previews must
        /// show the same pixels because the library does not render the layers again.
        /// After saving and reopening the document, the same layer must have its new visibility
        /// and the entire Image Data section must still match the original file byte for byte.
        /// </summary>
        /// <param name="fileName">The PSD or PSB whose first layer will be edited.</param>
        [TestCase("test.psd")]
        [TestCase("layered.psb")]
        public void Save_PngAfterVisibilityChange_PreservesLayerEditAndComposite(string fileName)
        {
            using var image = (PsdImage)Image.Load(GetTestDataPath(fileName));
            using var options = new PngOptions();
            var layer = image.Layers[0];
            string layerName = layer.Name;
            bool newVisibility = !layer.IsVisible;
            CompressionMethod originalCompression = image.Compression;
            byte[] originalPayload = image.CompositeData.ToArray();

            ImageResult before = ExportToStream(image, options);
            layer.IsVisible = newVisibility;
            ImageResult after = ExportToStream(image, options);
            AssertSamePixels(before, after);

            using var saved = new MemoryStream();
            image.Save(saved);
            saved.Position = 0;
            using var reloaded = (PsdImage)Image.Load(saved);
            var savedLayer = reloaded.Layers[0];
            Assert.That(savedLayer.Name, Is.EqualTo(layerName));
            Assert.That(savedLayer.IsVisible, Is.EqualTo(newVisibility));

            // Image Data starts with a two-byte compression field followed by the entire payload.
            Assert.That(reloaded.Compression, Is.EqualTo(originalCompression));
            Assert.That(reloaded.CompositeData.ToArray(), Is.EqualTo(originalPayload));
        }

        /// <summary>
        /// Compares the dimensions, channel layout and every decoded pixel of two PNGs.
        /// Different compression choices can produce different files with the same pixels.
        /// </summary>
        /// <param name="before">The first decoded preview.</param>
        /// <param name="after">The preview that must match it.</param>
        private static void AssertSamePixels(ImageResult before, ImageResult after)
        {
            Assert.That(after.Width, Is.EqualTo(before.Width));
            Assert.That(after.Height, Is.EqualTo(before.Height));
            Assert.That(after.Comp, Is.EqualTo(before.Comp));
            Assert.That(after.Data, Is.EqualTo(before.Data));
        }

        /// <summary>
        /// Exports to memory and rewinds the stream so StbImageSharp can decode the PNG from its signature.
        /// </summary>
        /// <param name="image">The document to export.</param>
        /// <param name="options">The PNG export options.</param>
        /// <param name="area">The rectangle to export, or null to omit the argument.</param>
        /// <returns>The decoded image in its original channel format.</returns>
        private static ImageResult ExportToStream(Image image, PngOptions options, Rectangle? area = null)
        {
            using var stream = new MemoryStream();
            if (area.HasValue) image.Save(stream, options, area.Value);
            else image.Save(stream, options);

            stream.Position = 0;
            return ImageResult.FromStream(stream);
        }

        /// <summary>
        /// Looks up each output pixel in the reference table using its canvas coordinates.
        /// Coordinates are added in 64 bits so even a crop starting at int.MaxValue stays outside the canvas.
        /// </summary>
        /// <param name="decoded">The PNG pixels returned by the independent decoder.</param>
        /// <param name="area">The requested area, or null for the full canvas.</param>
        private static void AssertReferencePixels(ImageResult decoded, Rectangle? area)
        {
            (byte R, byte G, byte B) black = (0, 0, 0);
            var colors = CompositeFixtureTests.ExpectedPixels;
            int width = colors.GetLength(1);
            int height = colors.GetLength(0);
            Rectangle region = area ?? Rectangle.Empty;
            if (region.IsEmpty) region = new Rectangle(0, 0, width, height);

            Assert.That(decoded.Width, Is.EqualTo(region.Width));
            Assert.That(decoded.Height, Is.EqualTo(region.Height));
            Assert.That(decoded.Comp, Is.EqualTo(ColorComponents.RedGreenBlue));
            for (int y = 0; y < region.Height; y++)
            {
                for (int x = 0; x < region.Width; x++)
                {
                    long sourceX = (long)region.X + x;
                    long sourceY = (long)region.Y + y;
                    var expected = sourceX >= 0 && sourceX < width && sourceY >= 0 && sourceY < height
                        ? colors[sourceY, sourceX]
                        : black;
                    int index = (y * region.Width + x) * 3;
                    var actual = (decoded.Data[index], decoded.Data[index + 1], decoded.Data[index + 2]);
                    Assert.That(actual, Is.EqualTo(expected), $"PNG pixel ({x}, {y}), canvas ({sourceX}, {sourceY})");
                }
            }
        }
    }
}
