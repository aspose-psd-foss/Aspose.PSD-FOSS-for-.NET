using System;
using System.IO;

namespace Aspose.PSD.FileFormats.Psd
{
    /// <summary>
    /// Exports a rectangular area of the saved RGB8 composite without rendering layers.
    /// </summary>
    internal sealed class PngCompositeWriter
    {
        private readonly PsdImage _image;
        private readonly RleCompositeReader? _rle;
        private readonly Rectangle _area;
        private readonly byte[] _row;

        /// <summary>
        /// Checks the PNG row length, validates the entire saved composite and allocates
        /// a reusable buffer for one source row. No output is written during these checks.
        /// </summary>
        /// <param name="image">The PSD or PSB containing the saved composite.</param>
        /// <param name="area">The requested area with positive dimensions.</param>
        internal PngCompositeWriter(PsdImage image, Rectangle area)
        {
            if ((long)area.Width * 3 + 1 > int.MaxValue)
            {
                throw new InvalidDataException("The PNG scanline size exceeds the supported range.");
            }

            _image = image;
            _area = area;
            _rle = PsdCompositeValidator.Validate(image);
            _row = new byte[image.Width * 3];
        }

        /// <summary>
        /// Writes the PNG at the current position. Pixels outside the canvas are black.
        /// </summary>
        /// <param name="destination">The writable stream, which remains open.</param>
        internal void Write(Stream destination)
        {
            PngChunkWriter.WriteHeader(destination, _area.Width, _area.Height);
            using (var chunks = new PngIdatStream(destination))
            using (var data = new ZlibWriter(chunks))
            {
                WriteRows(data);
            }

            PngChunkWriter.WriteEnd(destination);
        }

        /// <summary>
        /// Copies only the part of each output row that overlaps the canvas.
        /// Rows entirely outside the canvas are filled with black without reading the source.
        /// The first zero byte of every scanline selects PNG filter type 0.
        /// </summary>
        /// <param name="data">The single zlib stream shared by all PNG rows.</param>
        private void WriteRows(ZlibWriter data)
        {
            long left = Math.Max(0L, _area.X);
            long right = Math.Min(_image.Width, (long)_area.X + _area.Width);
            int rowLength = 1 + 3 * _area.Width;
            for (int y = 0; y < _area.Height; y++)
            {
                long sourceY = (long)_area.Y + y;
                if (right <= left || sourceY < 0 || sourceY >= _image.Height)
                {
                    data.WriteZeros(rowLength);
                    continue;
                }

                if (_rle == null)
                {
                    RawCompositeReader.ReadRow(_image, (int)sourceY, _row);
                }
                else
                {
                    _rle.ReadRow((int)sourceY, _row);
                }

                int prefix = 1 + 3 * (int)(left - _area.X);
                int length = 3 * (int)(right - left);
                data.WriteZeros(prefix);
                data.Write(_row.AsSpan(3 * (int)left, length));
                data.WriteZeros(rowLength - prefix - length);
            }
        }
    }
}
