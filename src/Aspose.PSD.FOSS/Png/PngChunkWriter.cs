using System;
using System.Buffers.Binary;
using System.IO;

namespace Aspose.PSD.FileFormats.Psd
{
    /// <summary>
    /// Writes PNG chunks with big-endian lengths and CRC-32 checksums.
    /// </summary>
    internal static class PngChunkWriter
    {
        private static readonly byte[] Signature = { 137, 80, 78, 71, 13, 10, 26, 10 };
        private static readonly uint[] CrcTable = CreateCrcTable();

        /// <summary>
        /// Writes the PNG signature and an IHDR chunk for non-interlaced RGB8 pixels.
        /// </summary>
        /// <param name="stream">The PNG destination.</param>
        /// <param name="width">The output width in pixels.</param>
        /// <param name="height">The output height in pixels.</param>
        internal static void WriteHeader(Stream stream, int width, int height)
        {
            stream.Write(Signature);
            Span<byte> header = stackalloc byte[13];
            header.Clear();
            BinaryPrimitives.WriteInt32BigEndian(header, width);
            BinaryPrimitives.WriteInt32BigEndian(header.Slice(4), height);
            header[8] = 8; // Bits per channel
            header[9] = 2; // Truecolor without alpha
            WriteChunk(stream, 0x49484452, header); // IHDR
        }

        /// <summary>
        /// Writes part of the compressed image as one IDAT chunk.
        /// </summary>
        /// <param name="stream">The PNG destination.</param>
        /// <param name="data">Consecutive bytes of the zlib stream.</param>
        internal static void WriteData(Stream stream, ReadOnlySpan<byte> data)
        {
            WriteChunk(stream, 0x49444154, data); // IDAT
        }

        /// <summary>
        /// Writes the empty IEND chunk that terminates the PNG.
        /// </summary>
        /// <param name="stream">The PNG destination.</param>
        internal static void WriteEnd(Stream stream)
        {
            WriteChunk(stream, 0x49454E44, ReadOnlySpan<byte>.Empty); // IEND
        }

        /// <summary>
        /// Writes a chunk and computes its CRC over the type and payload only.
        /// </summary>
        /// <param name="stream">The PNG destination.</param>
        /// <param name="type">Four ASCII letters packed in big-endian order.</param>
        /// <param name="data">The chunk payload.</param>
        private static void WriteChunk(Stream stream, uint type, ReadOnlySpan<byte> data)
        {
            Span<byte> header = stackalloc byte[8];
            BinaryPrimitives.WriteInt32BigEndian(header, data.Length);
            BinaryPrimitives.WriteUInt32BigEndian(header.Slice(4), type);
            stream.Write(header);
            stream.Write(data);
            uint crc = UpdateCrc(uint.MaxValue, header.Slice(4));
            crc = UpdateCrc(crc, data);
            BinaryPrimitives.WriteUInt32BigEndian(header, ~crc);
            stream.Write(header.Slice(0, 4));
        }

        /// <summary>
        /// Updates the running CRC before the final bit inversion.
        /// </summary>
        /// <param name="crc">The current checksum state.</param>
        /// <param name="bytes">The next bytes in the chunk.</param>
        /// <returns>The updated checksum state.</returns>
        private static uint UpdateCrc(uint crc, ReadOnlySpan<byte> bytes)
        {
            foreach (byte value in bytes)
            {
                crc = CrcTable[(crc ^ value) & 255] ^ (crc >> 8);
            }

            return crc;
        }

        /// <summary>
        /// Builds the byte lookup table for the reflected PNG CRC-32 polynomial.
        /// </summary>
        /// <returns>The CRC contribution of each possible byte.</returns>
        private static uint[] CreateCrcTable()
        {
            var table = new uint[256];
            for (uint i = 0; i < table.Length; i++)
            {
                uint value = i;
                for (int bit = 0; bit < 8; bit++)
                {
                    value = (value & 1) == 0 ? value >> 1 : (value >> 1) ^ 0xEDB88320u;
                }

                table[i] = value;
            }

            return table;
        }
    }
}
