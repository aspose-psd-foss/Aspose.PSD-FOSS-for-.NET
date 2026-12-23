using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.ImageOptions;
using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Aspose.PSD.FOSS.Tests
{
    /// <summary>
    /// Checks how PSD and PSB files store compressed rows for the red, green and blue channels.
    /// Covers pixel colors, invalid row lengths and errors during PNG export.
    /// </summary>
    public sealed class RleCompositeTests : PsdTestFixtureBase
    {
        /// <summary>
        /// Reads the bottom row first, then the top row, and checks each pixel against its expected RGB color.
        /// Saving the document after reading must reproduce the original file byte for byte.
        /// </summary>
        /// <param name="fileName">The RGB8 RLE fixture with known colors.</param>
        [TestCase("composite-rle.psd")]
        [TestCase("composite-rle.psb")]
        public void ReadRow_MatchesExpectedPixelsAndPreservesDocument(string fileName)
        {
            byte[] document = File.ReadAllBytes(GetTestDataPath(fileName));
            using var source = new MemoryStream(document, writable: false);
            using var image = (PsdImage)Image.Load(source);
            var reader = new RleCompositeReader(image);
            var row = new byte[image.Width * 3];
            for (int y = image.Height - 1; y >= 0; y--)
            {
                reader.ReadRow(y, row);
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
        /// Checks how PackBits copies 1 or 128 bytes and repeats a value 2 or 128 times in each channel.
        /// PNG export must accept no-op commands at the start, middle and end of the row.
        /// Reading the source row afterwards must return all 259 expected pixel colors.
        /// </summary>
        /// <param name="version">The PSD or PSB header version.</param>
        [TestCase(PsdHeader.PsdVersion)]
        [TestCase(PsdHeader.PsbVersion)]
        public void ReadRow_MixedPackets_DecodesAllChannels(ushort version)
        {
            const int width = 1 + 128 + 2 + 128;
            var packets = new List<byte>();
            var counts = new uint[3];
            var expected = new byte[3 * width];
            for (byte channel = 0; channel < 3; channel++)
            {
                int start = packets.Count;
                packets.AddRange(new byte[] { 128, 0, channel, 128, 127 });
                for (int i = 0; i < 128; i++)
                {
                    packets.Add((byte)(i + channel));
                }

                packets.AddRange(new byte[] { 255, (byte)(200 + channel), 129, (byte)(210 + channel), 128 });
                counts[channel] = (uint)(packets.Count - start);
                for (int x = 0; x < width; x++)
                {
                    int sample = x switch
                    {
                        0 => 0,
                        _ when x <= 128 => x - 1,
                        _ when x <= 130 => 200,
                        _ => 210
                    };
                    expected[3 * x + channel] = (byte)(sample + channel);
                }
            }

            byte[] document = BuildDocument(version, width, 1, counts, packets.ToArray());
            using var source = new MemoryStream(document);
            using var image = (PsdImage)Image.Load(source);
            using var png = new PngOptions();
            image.Save(Stream.Null, png);
            var row = new byte[expected.Length];
            new RleCompositeReader(image).ReadRow(0, row);
            Assert.That(row, Is.EqualTo(expected));
        }

        /// <summary>
        /// Uses no-op commands to make the red channel of a single pixel take exactly 65,536 bytes.
        /// Reading only 16 bits would give a length of zero. The full PSB length must yield RGB (11, 22, 33).
        /// </summary>
        [Test]
        public void ReadRow_PsbLargeCount_PreservesHighBits()
        {
            byte[] data = new byte[65536 + 4];
            data.AsSpan(0, 65534).Fill(128);
            new byte[] { 0, 11, 0, 22, 0, 33 }.CopyTo(data, 65534);
            using var source = new MemoryStream(BuildDocument(PsdHeader.PsbVersion, 1, 1, new uint[] { 65536, 2, 2 }, data));
            using var image = (PsdImage)Image.Load(source);
            var row = new byte[3];
            new RleCompositeReader(image).ReadRow(0, row);
            Assert.That(row, Is.EqualTo(new byte[] { 11, 22, 33 }));
        }

        /// <summary>
        /// Reads a PSB row that is 65,536 pixels wide. Each channel stores 512 blocks of 128 values.
        /// Checks that the values 0 through 127 repeat in order across the entire row in all three channels.
        /// </summary>
        [Test]
        public void ReadRow_WidePsb_DecodesAllLiteralPackets()
        {
            const int width = 65536;
            const int rowLength = width + width / 128;
            byte[] data = new byte[3 * rowLength];
            for (int offset = 0; offset < data.Length; offset += 129)
            {
                data[offset] = 127;
                for (int i = 0; i < 128; i++)
                {
                    data[offset + 1 + i] = (byte)i;
                }
            }

            uint[] counts = { rowLength, rowLength, rowLength };
            using var source = new MemoryStream(BuildDocument(PsdHeader.PsbVersion, width, 1, counts, data));
            using var image = (PsdImage)Image.Load(source);
            var row = new byte[3 * width];
            new RleCompositeReader(image).ReadRow(0, row);
            var expected = new byte[row.Length];
            for (int x = 0; x < width; x++)
            {
                expected.AsSpan(3 * x, 3).Fill((byte)(x % 128));
            }

            Assert.That(row, Is.EqualTo(expected));
        }

        /// <summary>
        /// Requests a row above the image, a row below it and a valid row with a buffer one byte too short.
        /// Each call must throw an exception and leave the buffer unchanged.
        /// </summary>
        /// <param name="fileName">The RGB8 RLE fixture to read.</param>
        [TestCase("composite-rle.psd")]
        [TestCase("composite-rle.psb")]
        public void ReadRow_InvalidArguments_LeaveBufferUnchanged(string fileName)
        {
            using var image = (PsdImage)Image.Load(GetTestDataPath(fileName));
            var reader = new RleCompositeReader(image);
            var row = new byte[image.Width * 3];
            Assert.Throws<ArgumentOutOfRangeException>(() => reader.ReadRow(-1, row));
            Assert.Throws<ArgumentOutOfRangeException>(() => reader.ReadRow(image.Height, row));
            Assert.Throws<ArgumentException>(() => reader.ReadRow(0, row.AsSpan(1)));
            Assert.That(row, Is.All.Zero);
        }

        /// <summary>
        /// Removes the last byte of the table that lists the compressed size of each row.
        /// Image.Load must throw PsdLoadException as soon as it finds the incomplete table.
        /// </summary>
        /// <param name="version">The PSD or PSB header version.</param>
        [TestCase(PsdHeader.PsdVersion)]
        [TestCase(PsdHeader.PsbVersion)]
        public void Load_TruncatedTable_ThrowsPsdLoadException(ushort version)
        {
            byte[] document = BuildDocument(version, 3, 1, new uint[] { 2, 2, 2 }, Array.Empty<byte>());
            using var source = new MemoryStream(document, 0, document.Length - 1);
            Assert.Throws<PsdLoadException>(() => Image.Load(source));
        }

        /// <summary>
        /// Builds files that load successfully but contain incorrect row lengths or damaged PackBits data.
        /// Cases include a byte assigned to the wrong row and a damaged row outside the requested crop.
        /// </summary>
        /// <returns>Named PSD and PSB cases with one error per document.</returns>
        private static IEnumerable<TestCaseData> InvalidDocuments()
        {
            foreach (ushort version in new[] { PsdHeader.PsdVersion, PsdHeader.PsbVersion })
            {
                string format = version == PsdHeader.PsdVersion ? "PSD" : "PSB";
                byte[] valid = { 254, 11, 254, 22, 254, 33 };
                var cases = new (string Name, uint[] Counts, byte[] Data)[]
                {
                    ("MissingByte", new uint[] { 2, 2, 2 }, valid.Take(5).ToArray()),
                    ("ExtraByte", new uint[] { 2, 2, 2 }, valid.Append((byte)128).ToArray()),
                    ("ShiftedBoundary", new uint[] { 1, 3, 2 }, valid),
                    ("EmptyRow", new uint[] { 0, 2, 2 }, new byte[] { 254, 22, 254, 33 }),
                    ("TruncatedLiteral", new uint[] { 3, 2, 2 }, new byte[] { 2, 1, 2, 254, 22, 254, 33 }),
                    ("TruncatedRepeat", new uint[] { 1, 2, 2 }, new byte[] { 254, 254, 22, 254, 33 }),
                    ("ShortRow", new uint[] { 2, 2, 2 }, new byte[] { 255, 11, 254, 22, 254, 33 }),
                    ("LongRepeat", new uint[] { 2, 2, 2 }, new byte[] { 253, 11, 254, 22, 254, 33 }),
                    ("LongLiteral", new uint[] { 5, 2, 2 }, new byte[] { 3, 1, 2, 3, 4, 254, 22, 254, 33 }),
                    ("PacketAfterWidth", new uint[] { 4, 2, 2 }, new byte[] { 254, 11, 0, 7, 254, 22, 254, 33 }),
                    ("OutsideCrop", new uint[] { 2, 2, 2, 2, 2, 2 }, new byte[] { 254, 1, 254, 2, 254, 3, 254, 4, 254, 5, 255, 6 })
                };
                foreach (var item in cases)
                {
                    byte[] document = BuildDocument(version, 3, item.Counts.Length / 3, item.Counts, item.Data);
                    yield return new TestCaseData(document).SetName($"Save_InvalidRle_{format}_{item.Name}");
                }
            }

            byte[] oversized = BuildDocument(PsdHeader.PsbVersion, 3, 1, new uint[] { 0x80000000u, 2, 2 }, new byte[4]);
            yield return new TestCaseData(oversized).SetName("Save_InvalidRle_PSB_CountAboveInt32");
        }

        /// <summary>
        /// Checks that exporting the whole image to a file or one pixel to a stream throws InvalidDataException.
        /// The file contents, stream contents and stream position must stay unchanged.
        /// Saving the original PSD or PSB must still reproduce every byte.
        /// </summary>
        /// <param name="document">A PSD or PSB that loads successfully but contains invalid RLE data.</param>
        [TestCaseSource(nameof(InvalidDocuments))]
        public void Save_InvalidRle_RejectsBeforeWriting(byte[] document)
        {
            using var source = new MemoryStream(document);
            using Image image = Image.Load(source);
            using var png = new PngOptions();
            string path = Path.Combine(_testDir, Path.GetRandomFileName());
            byte[] expected = { 1, 2, 3 };
            File.WriteAllBytes(path, expected);
            using var destination = new MemoryStream((byte[])expected.Clone());
            destination.Position = 1;

            Assert.Throws<InvalidDataException>(() => image.Save(path, png));
            Assert.Throws<InvalidDataException>(() => image.Save(destination, png, new Rectangle(0, 0, 1, 1)));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(expected));
            Assert.That(destination.Position, Is.EqualTo(1));
            Assert.That(destination.ToArray(), Is.EqualTo(expected));

            using var saved = new MemoryStream();
            image.Save(saved);
            Assert.That(saved.ToArray(), Is.EqualTo(document));
        }

        /// <summary>
        /// Builds an RGB8 document in memory. The caller supplies the row lengths separately from the
        /// compressed bytes so tests can deliberately place a row boundary in the wrong position.
        /// </summary>
        /// <param name="version">The PSD or PSB header version.</param>
        /// <param name="width">The width in pixels.</param>
        /// <param name="height">The height in pixels.</param>
        /// <param name="counts">Compressed byte counts for all red rows, then all green rows, then all blue rows.</param>
        /// <param name="data">The compressed rows in the same order as the byte counts.</param>
        /// <returns>The complete document bytes.</returns>
        private static byte[] BuildDocument(ushort version, int width, int height, uint[] counts, byte[] data)
        {
            using var stream = new MemoryStream();
            using var writer = new BigEndianWriter(stream, leaveOpen: true);
            writer.Write(BuildHeaderBytes(version, width: width, height: height));
            writer.Write(0); // Color mode data
            writer.Write(0); // Image resources
            if (version == PsdHeader.PsbVersion)
            {
                writer.Write(0L);
            }
            else
            {
                writer.Write(0);
            }

            writer.Write((ushort)CompressionMethod.RLE);
            foreach (uint count in counts)
            {
                if (version == PsdHeader.PsbVersion)
                {
                    writer.Write(count);
                }
                else
                {
                    writer.Write(checked((ushort)count));
                }
            }

            writer.Write(data);
            return stream.ToArray();
        }
    }
}
