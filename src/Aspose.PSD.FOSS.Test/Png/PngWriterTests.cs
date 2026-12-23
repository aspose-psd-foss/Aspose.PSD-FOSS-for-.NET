using Aspose.PSD.ImageOptions;
using NUnit.Framework;
using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace Aspose.PSD.FOSS.Tests
{
    /// <summary>
    /// Checks how PNG export packages the saved RGB pixels into chunks and compressed rows.
    /// </summary>
    public sealed class PngWriterTests : PsdTestFixtureBase
    {
        /// <summary>
        /// Exports a 3 × 2 image and checks the signature, RGB8 header and checksum of each chunk.
        /// Joins all IDAT chunks before decompression because they must form one zlib stream.
        /// Each row must start with filter byte zero followed by the three known RGB pixels.
        /// </summary>
        /// <param name="fileName">The document containing the six reference colors.</param>
        [TestCase("composite-raw.psd")]
        [TestCase("composite-rle.psb")]
        public void Save_FullCanvas_WritesRgbRowsInOneZlibStream(string fileName)
        {
            using Image image = Image.Load(GetTestDataPath(fileName));
            using var png = new PngOptions();
            string path = Path.Combine(_testDir, fileName + ".png");
            image.Save(path, png);

            byte[] bytes = File.ReadAllBytes(path);
            Assert.That(bytes.AsSpan(0, 8).ToArray(), Is.EqualTo(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }));
            int offset = 8;
            Assert.That(ReadChunk(bytes, ref offset, "IHDR"), Is.EqualTo(new byte[]
            {
                0, 0, 0, 3, 0, 0, 0, 2, // Width and height
                8, 2, 0, 0, 0 // RGB8, standard compression and filtering, no interlacing
            }));

            using var data = new MemoryStream();
            while (offset < bytes.Length - 12)
            {
                data.Write(ReadChunk(bytes, ref offset, "IDAT"));
            }

            Assert.That(ReadChunk(bytes, ref offset, "IEND"), Is.Empty);
            Assert.That(offset, Is.EqualTo(bytes.Length));

            byte[] zlib = data.ToArray();
            Assert.That(zlib[0], Is.EqualTo(0x78));
            Assert.That(zlib[1] & 0x20, Is.Zero, "A PNG cannot require a preset dictionary.");
            Assert.That(BinaryPrimitives.ReadUInt16BigEndian(zlib) % 31, Is.Zero);
            // Reference Adler-32 of the two uncompressed rows below, including both filter bytes.
            Assert.That(BinaryPrimitives.ReadUInt32BigEndian(zlib.AsSpan(zlib.Length - 4)), Is.EqualTo(0x505A08B2u));

            using var compressed = new MemoryStream(zlib, 2, zlib.Length - 6);
            using var deflate = new DeflateStream(compressed, CompressionMode.Decompress);
            using var rows = new MemoryStream();
            deflate.CopyTo(rows);
            Assert.That(rows.ToArray(), Is.EqualTo(new byte[]
            {
                0, 255, 10, 20, 15, 250, 25, 30, 35, 245,
                0, 240, 235, 40, 150, 45, 230, 225, 125, 50
            }));
        }

        /// <summary>
        /// Requests a row whose RGB bytes and filter byte cannot fit in a signed 32-bit length.
        /// Save must reject the area before creating a file or writing even the PNG signature to a stream.
        /// </summary>
        [Test]
        public void Save_RowLengthOverflows_RejectsAreaBeforeWriting()
        {
            using Image image = Image.Load(GetTestDataPath("composite-raw.psd"));
            using var png = new PngOptions();
            using var stream = new MemoryStream();
            string path = Path.Combine(_testDir, "overflow.png");
            var area = new Rectangle(0, 0, int.MaxValue, 1);

            Assert.Throws<InvalidDataException>(() => image.Save(path, png, area));
            Assert.Throws<InvalidDataException>(() => image.Save(stream, png, area));
            Assert.That(File.Exists(path), Is.False);
            Assert.That(stream.Length, Is.Zero);
        }

        /// <summary>
        /// Reads one chunk and checks its CRC bit by bit, independently of the writer's lookup table.
        /// </summary>
        /// <param name="bytes">The complete PNG file.</param>
        /// <param name="offset">The position of this chunk, advanced to the next chunk on return.</param>
        /// <param name="type">The expected four-letter chunk name.</param>
        /// <returns>The payload without the length, name or CRC.</returns>
        private static byte[] ReadChunk(byte[] bytes, ref int offset, string type)
        {
            int length = BinaryPrimitives.ReadInt32BigEndian(bytes.AsSpan(offset));
            Assert.That(length, Is.InRange(0, bytes.Length - offset - 12));
            Assert.That(Encoding.ASCII.GetString(bytes, offset + 4, 4), Is.EqualTo(type));
            uint crc = uint.MaxValue;
            foreach (byte value in bytes.AsSpan(offset + 4, length + 4))
            {
                crc ^= value;
                for (int bit = 0; bit < 8; bit++)
                {
                    crc = (crc >> 1) ^ ((crc & 1) == 1 ? 0xEDB88320u : 0u);
                }
            }

            Assert.That(BinaryPrimitives.ReadUInt32BigEndian(bytes.AsSpan(offset + 8 + length)), Is.EqualTo(~crc), type);
            byte[] payload = bytes.AsSpan(offset + 8, length).ToArray();
            offset += 12 + length;
            return payload;
        }
    }
}
