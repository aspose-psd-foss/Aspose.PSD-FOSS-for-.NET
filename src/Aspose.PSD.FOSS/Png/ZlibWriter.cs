using System;
using System.Buffers.Binary;
using System.IO;
using System.IO.Compression;

namespace Aspose.PSD.FileFormats.Psd
{
    /// <summary>
    /// Adds the zlib header and Adler-32 trailer around a single raw Deflate stream.
    /// </summary>
    internal sealed class ZlibWriter : IDisposable
    {
        private const uint Modulus = 65521;
        private static readonly byte[] Zeros = new byte[8192];
        private readonly Stream _output;
        private readonly DeflateStream _deflate;
        private uint _sum = 1;
        private uint _runningSum;
        private bool _disposed;

        /// <summary>
        /// Starts a zlib stream using Deflate and a 32 KiB window without a preset dictionary.
        /// </summary>
        /// <param name="output">The destination, which remains open after the trailer is written.</param>
        internal ZlibWriter(Stream output)
        {
            _output = output;
            output.Write(new byte[] { 0x78, 0x9C });
            _deflate = new DeflateStream(output, CompressionLevel.Optimal, leaveOpen: true);
        }

        /// <summary>
        /// Compresses the input and includes each uncompressed byte in the Adler-32 checksum.
        /// </summary>
        /// <param name="bytes">The next bytes of the uncompressed image.</param>
        internal void Write(ReadOnlySpan<byte> bytes)
        {
            _deflate.Write(bytes);
            while (!bytes.IsEmpty)
            {
                // Reduce both sums before a block of all 255 values could overflow a uint.
                int count = Math.Min(5552, bytes.Length);
                foreach (byte value in bytes.Slice(0, count))
                {
                    _sum += value;
                    _runningSum += _sum;
                }

                _sum %= Modulus;
                _runningSum %= Modulus;
                bytes = bytes.Slice(count);
            }
        }

        /// <summary>
        /// Compresses zero bytes for the filter and black pixels in fixed-size blocks.
        /// Updates Adler-32 for the entire run without visiting each zero individually.
        /// </summary>
        /// <param name="count">The number of zero bytes to compress.</param>
        internal void WriteZeros(int count)
        {
            // Each zero adds the unchanged first sum to the second sum.
            _runningSum = (uint)((_runningSum + (ulong)_sum * (uint)count) % Modulus);
            while (count > 0)
            {
                int length = Math.Min(count, Zeros.Length);
                _deflate.Write(Zeros, 0, length);
                count -= length;
            }
        }

        /// <summary>
        /// Finishes Deflate before appending the big-endian checksum of all uncompressed bytes.
        /// </summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _deflate.Dispose();
            Span<byte> trailer = stackalloc byte[4];
            BinaryPrimitives.WriteUInt32BigEndian(trailer, (_runningSum << 16) | _sum);
            _output.Write(trailer);
        }
    }
}
