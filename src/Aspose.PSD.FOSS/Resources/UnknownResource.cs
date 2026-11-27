namespace Aspose.PSD.FileFormats.Psd
{
    /// <summary>
    /// Represents a parsed PSD image resource block without any ID‑specific semantics.
    /// </summary>
    internal sealed class UnknownResource
    {
        /// <summary>
        /// Initializes a new instance of the <see cref="UnknownResource"/> class.
        /// </summary>
        /// <param name="resourceId">The PSD resource identifier.</param>
        /// <param name="name">The decoded Pascal resource name.</param>
        /// <param name="data">The raw resource payload.</param>
        public UnknownResource(short resourceId, string name, byte[] data)
        {
            ResourceId = resourceId;
            Name = name;
            Data = data;
        }

        /// <summary>
        /// Gets the PSD resource identifier.
        /// </summary>
        public short ResourceId { get; }

        /// <summary>
        /// Gets the decoded Pascal resource name.
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the raw resource payload bytes.
        /// </summary>
        public byte[] Data { get; }

        /// <summary>
        /// Loads one resource block from the reader, validating its envelope within the section.
        /// </summary>
        /// <param name="reader">The reader positioned at the start of a resource block.</param>
        /// <param name="sectionEnd">The byte position of the end of the resources section.</param>
        /// <returns>An <see cref="UnknownResource"/> instance.</returns>
        /// <exception cref="PsdLoadException">Thrown when the resource block is malformed.</exception>
        public static UnknownResource Load(BigEndianReader reader, long sectionEnd)
        {
            long startPos = reader.Position;
            string field = "signature";

            try
            {
                RequireBytes(reader, sectionEnd, startPos, ref field, 4, "signature");
                uint signature = reader.ReadUInt32();
                if (signature != 0x3842494D) // "8BIM"
                {
                    throw new PsdLoadException($"Malformed image resource block at offset {startPos}: invalid signature 0x{signature:X8}.");
                }

                RequireBytes(reader, sectionEnd, startPos, ref field, 2, "header resource ID");
                short resourceId = reader.ReadInt16();

                RequireBytes(reader, sectionEnd, startPos, ref field, 1, "name length");
                int nameLength = reader.ReadByte();
                RequireBytes(reader, sectionEnd, startPos, ref field, nameLength, "name");
                string name = System.Text.Encoding.ASCII.GetString(reader.ReadBytes(nameLength));
                if ((nameLength + 1) % 2 != 0)
                {
                    RequireBytes(reader, sectionEnd, startPos, ref field, 1, "name padding");
                    reader.ReadByte();
                }

                RequireBytes(reader, sectionEnd, startPos, ref field, 4, "payload length");
                int dataLength = reader.ReadInt32();
                if (dataLength < 0)
                {
                    throw new PsdLoadException($"Malformed image resource block at offset {startPos}: negative payload length {dataLength}.");
                }

                RequireBytes(reader, sectionEnd, startPos, ref field, dataLength, "payload");
                byte[] data = reader.ReadBytes(dataLength);
                if (dataLength % 2 != 0)
                {
                    RequireBytes(reader, sectionEnd, startPos, ref field, 1, "payload padding");
                    reader.ReadByte();
                }

                return new UnknownResource(resourceId, name, data);
            }
            catch (System.IO.EndOfStreamException ex)
            {
                throw new PsdLoadException($"Malformed image resource block at offset {startPos}: truncated {field}.", ex);
            }
        }

        /// <summary>
        /// Ensures that the current resource field fits within the declared section and the input stream.
        /// </summary>
        /// <param name="reader">The reader positioned at the field.</param>
        /// <param name="sectionEnd">The byte position of the end of the resources section.</param>
        /// <param name="startPos">The byte position of the resource block start.</param>
        /// <param name="field">The field reported if a subsequent read reaches the end of the stream.</param>
        /// <param name="count">The number of bytes required for the field.</param>
        /// <param name="reason">The field name used in malformed-block errors.</param>
        /// <exception cref="PsdLoadException">Thrown when the field exceeds the section or stream boundary.</exception>
        private static void RequireBytes(BigEndianReader reader, long sectionEnd, long startPos, ref string field, int count, string reason)
        {
            field = reason;
            if (reader.Position > sectionEnd || sectionEnd - reader.Position < count ||
                reader.Position > reader.Length || reader.Length - reader.Position < count)
            {
                throw new PsdLoadException($"Malformed image resource block at offset {startPos}: truncated {reason}.");
            }
        }

        /// <summary>
        /// Creates a public read‑only summary for this resource block.
        /// </summary>
        /// <returns>The public <see cref="PsdResourceInfo"/> summary with <see cref="PsdResourceKind.Unknown"/>.</returns>
        public PsdResourceInfo ToPublicInfo()
        {
            return new PsdResourceInfo(ResourceId, Name, PsdResourceKind.Unknown, Data.Length, null, null);
        }
    }
}
