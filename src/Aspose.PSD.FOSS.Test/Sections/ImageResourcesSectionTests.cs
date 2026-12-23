using Aspose.PSD.FileFormats.Psd;
using System.IO;
using NUnit.Framework;
using System.Collections.Generic;
using System;

namespace Aspose.PSD.FOSS.Tests
{

    /// <summary>
    /// Contains ImageResourcesSection tests.
    /// </summary>
    public sealed class ImageResourcesSectionTests : PsdTestFixtureBase
    {

        /// <summary>
        /// Tests that image resources are loaded as unknown blocks without ID-specific semantics.
        /// </summary>
        [Test]
        public void Load_Resources_ReadsBlocks()
        {
            byte[] resourcesPayload = BuildResourcesPayload(
                (ImageResourceIds.GlobalAngle, "glba", new byte[] { 0x00, 0x00, 0x00, 0x2D }),
                (ImageResourceIds.IccProfile, "icc", new byte[] { 0x49, 0x43, 0x43, 0x50 }),
                (ImageResourceIds.IccUntaggedProfile, string.Empty, new byte[] { 0x01 }));
            using var stream = new MemoryStream(resourcesPayload);
            using var reader = new BigEndianReader(stream, leaveOpen: true);

            var resources = new List<UnknownResource>();
            while (reader.Position < stream.Length)
            {
                UnknownResource? resource = UnknownResource.Load(reader, stream.Length);
                Assert.That(resource, Is.Not.Null);
                resources.Add(resource!);
            }

            Assert.That(resources, Has.Count.EqualTo(3));
            Assert.That(resources[0].ResourceId, Is.EqualTo(ImageResourceIds.GlobalAngle));
            Assert.That(resources[0].Data, Is.EqualTo(new byte[] { 0x00, 0x00, 0x00, 0x2D }));
            Assert.That(resources[0].Name, Is.EqualTo("glba"));
            Assert.That(resources[1].ResourceId, Is.EqualTo(ImageResourceIds.IccProfile));
            Assert.That(resources[1].Data, Is.EqualTo(new byte[] { 0x49, 0x43, 0x43, 0x50 }));
            Assert.That(resources[1].Name, Is.EqualTo("icc"));
            Assert.That(resources[2].ResourceId, Is.EqualTo(ImageResourceIds.IccUntaggedProfile));
            Assert.That(resources[2].Data, Is.EqualTo(new byte[] { 0x01 }));
            Assert.That(resources[2].Name, Is.EqualTo(string.Empty));
        }


        /// <summary>
        /// Tests that saving a document with image resources preserves the raw Image Resources section bytes.
        /// </summary>
        [Test]
        public void Save_Resources_PreservesRaw()
        {
            string testFile = Path.Combine(TestContext.CurrentContext.TestDirectory, "testdata", "test.psd");
            byte[] originalBytes = File.ReadAllBytes(testFile);
            string outputFile = GetPersistentArtifactPath("resources_roundtrip_test.psd");

            using var image = PsdImage.Load(testFile);
            image.Save(outputFile);
            LogArtifactDirectory(outputFile);

            byte[] savedBytes = File.ReadAllBytes(outputFile);
            byte[] originalResourcesSection = ExtractImageResourcesSection(originalBytes);
            byte[] savedResourcesSection = ExtractImageResourcesSection(savedBytes);

            Assert.That(savedResourcesSection, Is.EqualTo(originalResourcesSection));

            using var reloaded = PsdImage.Load(outputFile);
            Assert.That(reloaded.HasImageResources, Is.True);
            Assert.That(reloaded.ResourceCount, Is.EqualTo(26));
        }


        /// <summary>
        /// Tests that the resources fixture exposes unknown resource summaries and expected layer presence.
        /// </summary>
        [Test]
        public void Load_ResourcesFixture_Reads()
        {
            using var image = PsdImage.Load(GetTestDataPath("resources.psd"));

            Assert.That(image.ResourceCount, Is.EqualTo(28));
            Assert.That(image.Resources[0].Kind, Is.EqualTo(PsdResourceKind.Unknown));
            Assert.That(image.HasImageResources, Is.True);
            Assert.That(image.Layers, Has.Length.EqualTo(3));
        }


        /// <summary>
        /// Tests that saving the resources fixture preserves the raw Image Resources section bytes.
        /// </summary>
        [Test]
        public void Save_ResourcesFixture_Raw()
        {
            string testFile = GetTestDataPath("resources.psd");
            byte[] originalBytes = File.ReadAllBytes(testFile);
            string outputFile = GetPersistentArtifactPath("resources_fixture_roundtrip_test.psd");

            using var image = PsdImage.Load(testFile);
            image.Save(outputFile);
            LogArtifactDirectory(outputFile);

            byte[] savedBytes = File.ReadAllBytes(outputFile);
            Assert.That(ExtractImageResourcesSection(savedBytes), Is.EqualTo(ExtractImageResourcesSection(originalBytes)));
        }

        /// <summary>
        /// Rejects a truncated resource signature or resource ID at the block offset.
        /// </summary>
        /// <param name="availableBytes">The number of fixed-header bytes retained.</param>
        /// <param name="reason">The damaged field named in the exception.</param>
        [TestCase(1, "signature")]
        [TestCase(2, "signature")]
        [TestCase(3, "signature")]
        [TestCase(4, "header")]
        [TestCase(5, "header")]
        public void Load_Resources_TruncatedHeader_Throws(int availableBytes, string reason)
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
            Array.Resize(ref block, availableBytes);
            AssertMalformedBlock(block, block.Length, 0, reason);
        }

        /// <summary>
        /// Rejects a complete but invalid signature without another damaged field.
        /// </summary>
        [Test]
        public void Load_Resources_InvalidSignature_Throws()
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
            block[0] = 0;
            AssertMalformedBlock(block, block.Length, 0, "signature");
        }

        /// <summary>
        /// Rejects a missing Pascal name length byte after a complete resource ID.
        /// </summary>
        [Test]
        public void Load_Resources_MissingNameLength_Throws()
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
            Array.Resize(ref block, 6);
            AssertMalformedBlock(block, block.Length, 0, "name length");
        }

        /// <summary>
        /// Rejects a Pascal name that crosses the logical section boundary.
        /// </summary>
        [Test]
        public void Load_Resources_NameCrossesSection_Throws()
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
            AssertMalformedBlock(block, 9, 0, "name");
        }

        /// <summary>
        /// Rejects missing 2-byte alignment after an even-length Pascal name.
        /// </summary>
        [Test]
        public void Load_Resources_MissingNamePadding_Throws()
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
            AssertMalformedBlock(block, 11, 0, "name padding");
        }

        /// <summary>
        /// Rejects a payload length field that crosses the section boundary.
        /// </summary>
        /// <param name="lengthBytes">The available bytes of the four-byte field.</param>
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        public void Load_Resources_TruncatedLength_Throws(int lengthBytes)
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
            AssertMalformedBlock(block, 12 + lengthBytes, 0, "payload length");
        }

        /// <summary>
        /// Rejects a negative signed big-endian payload length.
        /// </summary>
        [Test]
        public void Load_Resources_NegativeLength_Throws()
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
            WriteUInt32BigEndian(block, 12, uint.MaxValue);
            AssertMalformedBlock(block, block.Length, 0, "negative payload length");
        }

        /// <summary>
        /// Rejects a declared payload length beyond the logical section boundary.
        /// </summary>
        [Test]
        public void Load_Resources_PayloadCrossesSection_Throws()
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
            AssertMalformedBlock(block, 12, 0, "payload length");
            AssertMalformedBlock(block, 16, 0, "payload");
        }

        /// <summary>
        /// Rejects a physically truncated payload even when the declared section end is larger.
        /// </summary>
        [Test]
        public void Load_Resources_PhysicallyTruncatedPayload_Throws()
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1, 2, 3, 4 }));
            Array.Resize(ref block, 18);
            AssertMalformedBlock(block, 20, 0, "payload");
        }

        /// <summary>
        /// Rejects a missing alignment byte after a one-byte payload.
        /// </summary>
        [Test]
        public void Load_Resources_MissingPayloadPadding_Throws()
        {
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "x", new byte[] { 1 }));
            Array.Resize(ref block, block.Length - 1);
            AssertMalformedBlock(block, block.Length, 0, "payload padding");
        }

        /// <summary>
        /// Reports the start of the second block after a valid first block.
        /// </summary>
        [Test]
        public void Load_Resources_SecondBlockOffset_Throws()
        {
            byte[] first = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
            byte[] second = BuildResourcesPayload((ImageResourceIds.IccProfile, "icc", new byte[] { 2 }));
            second[0] = 0;
            byte[] section = new byte[4 + first.Length + second.Length];
            WriteUInt32BigEndian(section, 0, (uint)(first.Length + second.Length));
            Buffer.BlockCopy(first, 0, section, 4, first.Length);
            Buffer.BlockCopy(second, 0, section, 4 + first.Length, second.Length);

            using var stream = new MemoryStream(section);
            using var reader = new BigEndianReader(stream, leaveOpen: true);
            PsdLoadException exception = Assert.Throws<PsdLoadException>(() => ImageResourcesSection.Load(reader));
            Assert.That(exception.Message, Does.Contain($"offset {first.Length}"));
            Assert.That(exception.Message, Does.Contain("signature"));
        }

        /// <summary>
        /// Accepts the maximum-length Pascal resource name without crossing the section boundary.
        /// </summary>
        [Test]
        public void Load_Resources_MaximumLengthName_ReadsBlock()
        {
            string name = new string('n', byte.MaxValue);
            byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, name, new byte[] { 1 }));
            using var stream = new MemoryStream(block);
            using var reader = new BigEndianReader(stream, leaveOpen: true);

            UnknownResource resource = UnknownResource.Load(reader, block.Length);

            Assert.That(resource.Name, Is.EqualTo(name));
            Assert.That(resource.Data, Is.EqualTo(new byte[] { 1 }));
            Assert.That(reader.Position, Is.EqualTo(block.Length));
        }

        /// <summary>
        /// Rejects a malformed resource block through the public PSD and PSB load paths.
        /// </summary>
        /// <param name="fileName">The PSD or PSB fixture name.</param>
        [TestCase("test.psd")]
        [TestCase("basic.psb")]
        public void Load_MalformedResourceInDocument_Throws(string fileName)
        {
            byte[] document = File.ReadAllBytes(GetTestDataPath(fileName));
            int colorModeLength = BigEndianBitConverter.ToInt32(document, 26);
            int sectionLengthOffset = 30 + colorModeLength;
            int sectionLength = BigEndianBitConverter.ToInt32(document, sectionLengthOffset);
            int blockOffset = sectionLengthOffset + 4;
            Assert.That(sectionLength, Is.GreaterThanOrEqualTo(4));
            Assert.That(document[blockOffset], Is.EqualTo((byte)'8'));
            Assert.That(document[blockOffset + 1], Is.EqualTo((byte)'B'));
            document[blockOffset] = 0;

            using var stream = new MemoryStream(document);
            PsdLoadException exception = Assert.Throws<PsdLoadException>(() =>
            {
                using var image = PsdImage.Load(stream);
            });
            Assert.That(exception.Message, Does.Contain("offset 0"));
            Assert.That(exception.Message, Does.Contain("signature"));
        }

        /// <summary>
        /// Preserves the full PSD and PSB bytes when saving without mutation.
        /// </summary>
        /// <param name="fileName">The fixture name.</param>
        [TestCase("resources.psd")]
        [TestCase("basic.psb")]
        public void Save_Resources_ByteExact(string fileName)
        {
            AssertByteExactRoundTrip(fileName);
        }

        /// <summary>
        /// Asserts the error type, block offset, and damaged envelope field.
        /// </summary>
        /// <param name="bytes">The physical bytes of the resource section.</param>
        /// <param name="sectionEnd">The declared end of the resource section.</param>
        /// <param name="blockOffset">The start of the damaged block.</param>
        /// <param name="reason">The field named in the error.</param>
        private static void AssertMalformedBlock(byte[] bytes, long sectionEnd, long blockOffset, string reason)
        {
            using var stream = new MemoryStream(bytes);
            using var reader = new BigEndianReader(stream, leaveOpen: true);
            reader.Seek(blockOffset, SeekOrigin.Begin);
            PsdLoadException exception = Assert.Throws<PsdLoadException>(() => UnknownResource.Load(reader, sectionEnd));
            Assert.That(exception.Message, Does.Contain($"offset {blockOffset}"));
            Assert.That(exception.Message, Does.Contain(reason));
        }
    }
}
