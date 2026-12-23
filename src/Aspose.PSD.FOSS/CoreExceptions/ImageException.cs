using System;

namespace Aspose.PSD.CoreExceptions
{
    /// <summary>
    /// The exception thrown when an image operation fails.
    /// </summary>
    public class ImageException : Exception
    {
        /// <summary>
        /// Initializes the exception with a description of the failure.
        /// </summary>
        public ImageException(string message) : base(message) { }

        /// <summary>
        /// Initializes the exception with a description and the underlying error.
        /// </summary>
        public ImageException(string message, Exception innerException) : base(message, innerException) { }
    }
}
