using Aspose.PSD.CoreExceptions;
using System;
using System.IO;

namespace Aspose.PSD
{
    /// <summary>
    /// Provides the Aspose.PSD-compatible base image entry point for loading PSD/PSB documents.
    /// </summary>
    public abstract class Image : IDisposable
    {
        /// <summary>
        /// Gets the image width in pixels.
        /// </summary>
        public abstract int Width { get; }

        /// <summary>
        /// Gets the image height in pixels.
        /// </summary>
        public abstract int Height { get; }

        /// <summary>
        /// Gets the image bounds.
        /// </summary>
        public Rectangle Bounds => new Rectangle(0, 0, Width, Height);

        /// <summary>
        /// Loads a new image from the specified file path.
        /// </summary>
        /// <param name="filePath">The file path to load image from.</param>
        /// <returns>The loaded image.</returns>
        public static Image Load(string filePath)
        {
            return (Image)ImageLoader.Load(filePath);
        }

        /// <summary>
        /// Loads a new image from the specified stream.
        /// </summary>
        /// <param name="stream">The stream to load image from.</param>
        /// <returns>The loaded image.</returns>
        public static Image Load(Stream stream)
        {
            return (Image)ImageLoader.Load(stream);

        }

        /// <summary>
        /// Saves the image data to the specified file path.
        /// </summary>
        /// <param name="filePath">The destination file path.</param>
        public abstract void Save(string filePath);

        /// <summary>
        /// Saves the image data to the specified stream.
        /// </summary>
        /// <param name="stream">The destination stream.</param>
        public abstract void Save(Stream stream);

        /// <summary>
        /// Exports the whole image to a file using the specified format.
        /// </summary>
        /// <param name="filePath">The destination file path.</param>
        /// <param name="options">The export options.</param>
        public virtual void Save(string filePath, ImageOptionsBase options)
        {
            Save(filePath, options, Rectangle.Empty);
        }

        /// <summary>
        /// Exports the requested area to a file. PNG export validates the entire saved composite
        /// before creating or replacing the file and closes the file after writing.
        /// </summary>
        /// <param name="filePath">The destination file path.</param>
        /// <param name="options">The export options.</param>
        /// <param name="boundsRectangle">The area to export, or <see cref="Rectangle.Empty"/> for the whole image.
        /// PNG export preserves the requested dimensions and fills pixels outside the canvas with black.</param>
        public virtual void Save(string filePath, ImageOptionsBase options, Rectangle boundsRectangle)
        {
            if (filePath == null) throw new ArgumentNullException(nameof(filePath));
            if (options == null) throw new ArgumentNullException(nameof(options));
            if (filePath.Length == 0) throw new ArgumentException("The destination path is empty.", nameof(filePath));
            try
            {
                ValidateExportBounds(boundsRectangle);
            }
            catch (ArgumentOutOfRangeException error)
            {
                throw new ImageSaveException("Image export failed.", error);
            }

            Action<Stream> write = PrepareExport(options, boundsRectangle);
            using var stream = File.Create(filePath);
            write(stream);
        }

        /// <summary>
        /// Exports the whole image at the current stream position and leaves the stream open.
        /// </summary>
        /// <param name="stream">The writable destination stream.</param>
        /// <param name="optionsBase">The export options.</param>
        public void Save(Stream stream, ImageOptionsBase optionsBase)
        {
            Save(stream, optionsBase, Rectangle.Empty);
        }

        /// <summary>
        /// Exports the requested area at the current stream position and leaves the stream open.
        /// PNG export validates the entire saved composite before writing the first byte.
        /// </summary>
        /// <param name="stream">The writable destination stream.</param>
        /// <param name="optionsBase">The export options.</param>
        /// <param name="boundsRectangle">The area to export, or <see cref="Rectangle.Empty"/> for the whole image.
        /// PNG export preserves the requested dimensions and fills pixels outside the canvas with black.</param>
        public virtual void Save(Stream stream, ImageOptionsBase optionsBase, Rectangle boundsRectangle)
        {
            if (stream == null) throw new ArgumentNullException(nameof(stream));
            if (optionsBase == null) throw new ArgumentNullException(nameof(optionsBase));
            if (!stream.CanWrite) throw new ArgumentException("The destination stream must be writable.", nameof(stream));
            ValidateExportBounds(boundsRectangle);

            Action<Stream> write = PrepareExport(optionsBase, boundsRectangle);
            write(stream);
        }

        /// <summary>
        /// Prepares the requested area for export without writing any data.
        /// Overrides must validate the source before returning the writer.
        /// The base implementation rejects all export formats.
        /// </summary>
        /// <param name="options">The options for the requested output format.</param>
        /// <param name="boundsRectangle">The area to export, or <see cref="Rectangle.Empty"/> for the whole image.</param>
        /// <returns>A delegate that writes at the current stream position and leaves the stream open.</returns>
        internal virtual Action<Stream> PrepareExport(ImageOptionsBase options, Rectangle boundsRectangle)
        {
            throw new NotSupportedException($"Export with {options.GetType().Name} is not supported by {GetType().Name}.");
        }

        /// <summary>
        /// Checks the export dimensions. The area may extend beyond the canvas.
        /// </summary>
        /// <param name="boundsRectangle">The requested area, or <see cref="Rectangle.Empty"/> for the whole image.</param>
        private static void ValidateExportBounds(Rectangle boundsRectangle)
        {
            if (!boundsRectangle.IsEmpty && (boundsRectangle.Width <= 0 || boundsRectangle.Height <= 0))
            {
                throw new ArgumentOutOfRangeException(nameof(boundsRectangle), "The export width and height must be positive.");
            }
        }

        /// <summary>
        /// Releases resources used by the image.
        /// </summary>
        public abstract void Dispose();
    }
}
