using System;
using System.IO;

namespace Aspose.PSD.FileFormats.Psd
{
    /// <summary>
    /// Wraps each write from the compressor in an IDAT chunk without buffering the complete PNG.
    /// The caller owns the destination stream.
    /// </summary>
    internal sealed class PngIdatStream : Stream
    {
        private readonly Stream _destination;

        /// <summary>
        /// Creates a write-only adapter for the image data portion of a PNG.
        /// </summary>
        /// <param name="destination">The stream positioned after the PNG header.</param>
        internal PngIdatStream(Stream destination)
        {
            _destination = destination;
        }

        /// <summary>Gets whether the stream supports reading.</summary>
        public override bool CanRead => false;

        /// <summary>Gets whether the stream supports seeking.</summary>
        public override bool CanSeek => false;

        /// <summary>Gets whether the destination accepts writes.</summary>
        public override bool CanWrite => _destination.CanWrite;

        /// <summary>The adapter does not track the compressed length.</summary>
        public override long Length => throw new NotSupportedException();

        /// <summary>The adapter does not expose a seek position.</summary>
        public override long Position
        {
            get => throw new NotSupportedException();
            set => throw new NotSupportedException();
        }

        /// <summary>Writes the specified byte range as an IDAT chunk.</summary>
        /// <param name="buffer">The compressed bytes.</param>
        /// <param name="offset">The first byte to write.</param>
        /// <param name="count">The number of bytes to write.</param>
        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

        /// <summary>Writes a block of the zlib stream as an IDAT chunk.</summary>
        /// <param name="buffer">The bytes to write.</param>
        public override void Write(ReadOnlySpan<byte> buffer) => PngChunkWriter.WriteData(_destination, buffer);

        /// <summary>Flushes the caller's destination stream.</summary>
        public override void Flush() => _destination.Flush();

        /// <summary>Reading is unsupported on this write-only stream.</summary>
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();

        /// <summary>Seeking is unsupported because chunks are written sequentially.</summary>
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();

        /// <summary>Changing the length is unsupported because chunks are written sequentially.</summary>
        public override void SetLength(long value) => throw new NotSupportedException();
    }
}
