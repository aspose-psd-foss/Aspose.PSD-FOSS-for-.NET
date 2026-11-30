---
id: "aspose-psd-foss-for-net-26-11-release-notes"
slug: "aspose-psd-foss-for-net-26-11-release-notes"
linktitle: "Aspose.PSD FOSS for .NET 26.11 - Release Notes"
title: "Aspose.PSD FOSS for .NET 26.11 - Release Notes"
description: "Aspose.PSD FOSS for .NET 26.11 - Release Notes – the latest updates and examples."
---

This page contains release notes for [Aspose.PSD FOSS for .NET 26.11](https://www.nuget.org/packages/Aspose.PSD.FOSS/)

# Release Aspose.PSD FOSS for .NET 26.11

| **Key**       | **Summary**                                                                               | **Category** |
|:--------------|:------------------------------------------------------------------------------------------|:-------------|
| PSDFOSS-2     | Report errors for corrupted PSD image resources in Aspose.PSD FOSS                            | Feature |


This  product provides functionality for PSD/PSB file processing. It is a simple library that helps you get started working with PSD and PSB files quickly. The first version focuses primarily on metadata exploration.

Please note that Aspose also offers the enterprise-quality Aspose.PSD, which additionally supports the AI file format, the ability to modify layers, masks, groups, effects, smart objects, and much more, as well as rendering of changes. So if the functionality of the FOSS version is not sufficient for your needs, visit https://releases.aspose.com/psd/ (available for .NET, Java, and Python).


## **Public API Changes**

# **Added APIs:**
- None

# **Removed APIs:**  
- None


## **Usage examples:**

**PSDFOSS-2. Report errors for corrupted PSD image resources in Aspose.PSD FOSS**

{{< highlight csharp >}}
static void AssertMalformedBlock(byte[] bytes, long sectionEnd, long blockOffset, string reason)
{
    using var stream = new MemoryStream(bytes);
    using var reader = new BigEndianReader(stream, leaveOpen: true);
    reader.Seek(blockOffset, SeekOrigin.Begin);
    PsdLoadException exception = Assert.Throws<PsdLoadException>(() => UnknownResource.Load(reader, sectionEnd));
    Assert.That(exception.Message, Does.Contain($"offset {blockOffset}"));
    Assert.That(exception.Message, Does.Contain(reason));
}

static byte[] BuildResourcesPayload(params (short resourceId, string name, byte[] data)[] resources)
{
    using var stream = new MemoryStream();

    void WriteInt16(short value)
    {
        stream.WriteByte((byte)(value >> 8));
        stream.WriteByte((byte)value);
    }

    void WriteInt32(int value)
    {
        stream.WriteByte((byte)(value >> 24));
        stream.WriteByte((byte)(value >> 16));
        stream.WriteByte((byte)(value >> 8));
        stream.WriteByte((byte)value);
    }

    foreach ((short resourceId, string name, byte[] data) in resources)
    {
        stream.Write(System.Text.Encoding.ASCII.GetBytes("8BIM"));
        WriteInt16(resourceId);

        byte[] nameBytes = System.Text.Encoding.ASCII.GetBytes(name);
        stream.WriteByte((byte)nameBytes.Length);
        stream.Write(nameBytes);
        if ((nameBytes.Length + 1) % 2 != 0)
        {
            stream.WriteByte(0);
        }

        WriteInt32(data.Length);
        stream.Write(data);
        if (data.Length % 2 == 1)
        {
            stream.WriteByte(0);
        }
    }

    return stream.ToArray();
}

byte[] block = BuildResourcesPayload((ImageResourceIds.GlobalAngle, "glba", new byte[] { 1 }));
AssertMalformedBlock(block, 12, 0, "payload length");
AssertMalformedBlock(block, 16, 0, "payload");

{{< /highlight >}}