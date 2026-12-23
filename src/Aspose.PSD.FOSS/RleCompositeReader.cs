using System;
using System.IO;

namespace Aspose.PSD.FileFormats.Psd
{
    /// <summary>
    /// Reads planar RGB8 PackBits data using a row index and one reusable channel buffer.
    /// </summary>
    internal sealed class RleCompositeReader
    {
        private readonly PsdImage _image;
        private readonly int[] _offsets;
        private readonly byte[] _channelRow;

        /// <summary>
        /// Checks the parsed length table before allocating the row index and decode buffer.
        /// </summary>
        /// <param name="image">The RGB8 RLE document to read.</param>
        internal RleCompositeReader(PsdImage image)
        {
            ImageDataStructure structure = image.CompositeStructure;
            uint[] counts = structure.RowByteCounts;
            int fieldSize = structure.RowLengthFieldSize;
            if (counts.Length != 3 * image.Height || fieldSize != (image.IsPsb ? sizeof(uint) : sizeof(ushort)))
            {
                throw new InvalidDataException("The RLE row table does not match the RGB8 document header.");
            }

            // The header limits height to 300,000. Individual PSB counts can exceed Int32.MaxValue.
            int tableLength = counts.Length * fieldSize;
            long end = tableLength;
            foreach (uint count in counts)
            {
                end += count;
                if (end > image.CompositeData.Length)
                {
                    throw new InvalidDataException("An RLE row extends beyond the Image Data section.");
                }
            }

            if (end != image.CompositeData.Length)
            {
                throw new InvalidDataException("The RLE row table leaves unassigned bytes after the last row.");
            }

            _image = image;
            _offsets = new int[counts.Length + 1];
            _offsets[0] = tableLength;
            for (int i = 0; i < counts.Length; i++)
            {
                _offsets[i + 1] = _offsets[i] + (int)counts[i];
            }

            _channelRow = new byte[image.Width];
        }

        /// <summary>
        /// Checks every row in all three planes, including rows outside a requested export area.
        /// </summary>
        internal void ValidateRows()
        {
            for (int i = 0; i < _offsets.Length - 1; i++)
            {
                DecodeChannelRow(i);
            }
        }

        /// <summary>
        /// Interleaves the red, green and blue samples of a canvas row into RGB triplets.
        /// </summary>
        /// <param name="y">The zero-based canvas row.</param>
        /// <param name="destination">A buffer with at least three bytes per pixel.</param>
        internal void ReadRow(int y, Span<byte> destination)
        {
            if (y < 0 || y >= _image.Height)
            {
                throw new ArgumentOutOfRangeException(nameof(y));
            }

            if (destination.Length < _image.Width * 3)
            {
                throw new ArgumentException("The destination cannot hold a full RGB row.", nameof(destination));
            }

            for (int channel = 0; channel < 3; channel++)
            {
                DecodeChannelRow(channel * _image.Height + y);
                for (int x = 0; x < _channelRow.Length; x++)
                {
                    destination[3 * x + channel] = _channelRow[x];
                }
            }
        }

        /// <summary>
        /// Decodes one table entry into the reusable channel buffer.
        /// </summary>
        /// <param name="index">The row index across the consecutive R, G and B planes.</param>
        private void DecodeChannelRow(int index)
        {
            int start = _offsets[index];
            int length = _offsets[index + 1] - start;
            PackBitsDecoder.DecodeRow(_image.CompositeData.Slice(start, length), _channelRow);
        }
    }
}
