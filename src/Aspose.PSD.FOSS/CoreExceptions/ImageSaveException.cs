using System;

namespace Aspose.PSD.CoreExceptions
{
    /// <summary>
    /// The exception thrown when saving an image fails.
    /// </summary>
    public class ImageSaveException : ImageException
    {
        /// <summary>
        /// Initializes the exception with a description of the failure.
        /// </summary>
        public ImageSaveException(string message) : base(message) { }

        /// <summary>
        /// Initializes the exception with a description and the underlying error.
        /// </summary>
        public ImageSaveException(string message, Exception innerException) : base(message, innerException) { }
    }
}
