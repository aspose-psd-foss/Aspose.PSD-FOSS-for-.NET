using System;
using System.IO;

namespace Aspose.PSD.FileFormats.Psd
{
    /// <summary>
    /// Decodes PackBits packets within a single PSD or PSB channel row.
    /// </summary>
    internal static class PackBitsDecoder
    {
        /// <summary>
        /// Consumes the entire compressed row and fills exactly one channel row.
        /// </summary>
        /// <param name="source">The bytes assigned to this row by the RLE length table.</param>
        /// <param name="destination">One byte per pixel in the uncompressed row.</param>
        internal static void DecodeRow(ReadOnlySpan<byte> source, Span<byte> destination)
        {
            while (!source.IsEmpty)
            {
                byte control = source[0];
                source = source.Slice(1);
                if (control == 128) continue; // No-op, also valid after the last pixel.

                bool literal = control < 128;
                int count = literal ? control + 1 : 257 - control;
                int inputLength = literal ? count : 1;
                if (source.Length < inputLength)
                {
                    throw new InvalidDataException("A PackBits packet extends beyond the compressed row.");
                }

                if (destination.Length < count)
                {
                    throw new InvalidDataException("A PackBits packet exceeds the image width.");
                }

                if (literal)
                {
                    source.Slice(0, count).CopyTo(destination);
                }
                else
                {
                    destination.Slice(0, count).Fill(source[0]);
                }

                source = source.Slice(inputLength);
                destination = destination.Slice(count);
            }

            if (!destination.IsEmpty)
            {
                throw new InvalidDataException("The decoded PackBits row is shorter than the image width.");
            }
        }
    }
}
