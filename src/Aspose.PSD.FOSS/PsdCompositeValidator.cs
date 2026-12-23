using System;
using System.IO;

namespace Aspose.PSD.FileFormats.Psd
{
    /// <summary>
    /// Checks availability, format and integrity of the saved composite before export.
    /// </summary>
    internal static class PsdCompositeValidator
    {
        private const short VersionInfoResourceId = 1057;
        private const int HasRealMergedDataOffset = 4;

        /// <summary>
        /// Checks that the document contains three saved 8-bit RGB channels.
        /// For Raw data, checks that all three planes fit. For RLE, checks the row lengths
        /// and decodes every row, including rows outside the requested area.
        /// </summary>
        /// <param name="image">The document whose saved image will be exported.</param>
        /// <returns>The validated RLE reader for reuse during export, or null for Raw data.</returns>
        internal static RleCompositeReader? Validate(PsdImage image)
        {
            foreach (var resource in image.ParsedResources)
            {
                if (resource.ResourceId != VersionInfoResourceId) continue;

                if (resource.Data.Length <= HasRealMergedDataOffset)
                {
                    throw new InvalidDataException("Version Info (1057) is missing the hasRealMergedData flag.");
                }

                if (resource.Data[HasRealMergedDataOffset] == 0)
                {
                    throw new InvalidOperationException("Version Info (1057) indicates that no merged image is available.");
                }
            }

            if (!image.HasMergedImageData)
            {
                throw new InvalidOperationException("The Image Data section contains no composite data.");
            }

            if (image.Header.OriginalColorMode != ColorModes.Rgb)
            {
                throw new NotSupportedException($"PNG export requires an RGB composite. Found {image.Header.OriginalColorMode} at load time.");
            }

            if (image.ColorMode != ColorModes.Rgb)
            {
                throw new NotSupportedException($"PNG export requires RGB color mode. Found {image.ColorMode}.");
            }

            if (image.BitsPerChannel != 8)
            {
                throw new NotSupportedException($"PNG export requires 8 bits per channel. Found {image.BitsPerChannel}.");
            }

            if (image.ChannelsCount != 3)
            {
                throw new NotSupportedException($"PNG export requires three RGB channels. Found {image.ChannelsCount} channels.");
            }

            if (image.Compression == CompressionMethod.Raw)
            {
                RawCompositeReader.ValidateLayout(image);
                return null;
            }

            if (image.Compression == CompressionMethod.RLE)
            {
                var reader = new RleCompositeReader(image);
                reader.ValidateRows();
                return reader;
            }

            throw new NotSupportedException($"PNG export requires Raw or RLE compression. Found {image.Compression}.");
        }
    }
}
