using System;
using System.IO;

namespace Aspose.PSD.FileFormats.Psd
{
    /// <summary>
    /// Reads interleaved RGB rows from the three consecutive planes of a Raw RGB8 composite.
    /// </summary>
    internal static class RawCompositeReader
    {
        /// <summary>
        /// Checks that the payload contains all three planes. Bytes after the blue plane are ignored.
        /// </summary>
        /// <param name="image">The Raw RGB8 document to check.</param>
        /// <returns>The number of bytes in one channel plane.</returns>
        internal static int ValidateLayout(PsdImage image)
        {
            // PSD and PSB dimensions fit in int, but their product can exceed the array index range.
            long planeLength = (long)image.Width * image.Height;
            long requiredLength = planeLength * 3;
            if (image.CompositeData.Length < requiredLength)
            {
                throw new InvalidDataException(
                    $"Raw RGB8 composite requires at least {requiredLength} bytes. Found {image.CompositeData.Length}.");
            }

            return (int)planeLength;
        }

        /// <summary>
        /// Copies a full row from the red, green and blue planes into consecutive RGB triplets.
        /// </summary>
        /// <param name="image">The Raw RGB8 document validated for export.</param>
        /// <param name="y">The zero-based row index.</param>
        /// <param name="destination">A buffer with at least three bytes per pixel.</param>
        internal static void ReadRow(PsdImage image, int y, Span<byte> destination)
        {
            int planeLength = ValidateLayout(image);
            int width = image.Width;
            if (y < 0 || y >= image.Height)
            {
                throw new ArgumentOutOfRangeException(nameof(y));
            }

            if (destination.Length < width * 3)
            {
                throw new ArgumentException("The destination cannot hold a full RGB row.", nameof(destination));
            }

            ReadOnlySpan<byte> data = image.CompositeData;
            int offset = y * width;
            ReadOnlySpan<byte> red = data.Slice(offset, width);
            ReadOnlySpan<byte> green = data.Slice(planeLength + offset, width);
            ReadOnlySpan<byte> blue = data.Slice(2 * planeLength + offset, width);
            for (int x = 0; x < width; x++)
            {
                destination[3 * x] = red[x];
                destination[3 * x + 1] = green[x];
                destination[3 * x + 2] = blue[x];
            }
        }
    }
}
