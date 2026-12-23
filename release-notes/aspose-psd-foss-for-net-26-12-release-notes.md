---
id: "aspose-psd-foss-for-net-26-12-release-notes"
slug: "aspose-psd-foss-for-net-26-12-release-notes"
linktitle: "Aspose.PSD FOSS for .NET 26.12 - Release Notes"
title: "Aspose.PSD FOSS for .NET 26.12 - Release Notes"
description: "Aspose.PSD FOSS for .NET 26.12 - Release Notes – the latest updates and examples."
---

This page contains release notes for [Aspose.PSD FOSS for .NET 26.12](https://www.nuget.org/packages/Aspose.PSD.FOSS/)

# Release Aspose.PSD FOSS for .NET 26.12

| **Key**       | **Summary**                                                                               | **Category** |
|:--------------|:------------------------------------------------------------------------------------------|:-------------|
| PSDFOSS-4     | Support of the export from psd to png file                                                | Feature      |

This product provides functionality for PSD/PSB file processing. It is a simple library that helps you get started working with PSD and PSB files quickly. The first version focuses primarily on metadata exploration.

Please note that Aspose also offers the enterprise-quality Aspose.PSD, which additionally supports the AI file format, the ability to modify layers, masks, groups, effects, smart objects, and much more, as well as rendering of changes. So if the functionality of the FOSS version is not sufficient for your needs, visit https://releases.aspose.com/psd/ (available for .NET, Java, and Python).

## **Public API Changes**

# **Added APIs:**
M:Aspose.PSD.Image.Save(System.String,Aspose.PSD.ImageOptionsBase)
M:Aspose.PSD.Image.Save(System.String,Aspose.PSD.ImageOptionsBase,Aspose.PSD.Rectangle)
M:Aspose.PSD.Image.Save(System.IO.Stream,Aspose.PSD.ImageOptionsBase)
M:Aspose.PSD.Image.Save(System.IO.Stream,Aspose.PSD.ImageOptionsBase,Aspose.PSD.Rectangle)
T:Aspose.PSD.ImageOptionsBase
M:Aspose.PSD.ImageOptionsBase.#ctor
M:Aspose.PSD.ImageOptionsBase.Dispose
T:Aspose.PSD.ImageOptions.PngOptions
M:Aspose.PSD.ImageOptions.PngOptions.#ctor
T:Aspose.PSD.CoreExceptions.ImageException
M:Aspose.PSD.CoreExceptions.ImageException.#ctor(System.String)
M:Aspose.PSD.CoreExceptions.ImageException.#ctor(System.String,System.Exception)
T:Aspose.PSD.CoreExceptions.ImageSaveException
M:Aspose.PSD.CoreExceptions.ImageSaveException.#ctor(System.String)
M:Aspose.PSD.CoreExceptions.ImageSaveException.#ctor(System.String,System.Exception)

# **Removed APIs:**  
- None

## **Usage examples:**

**PSDFOSS-4. Support of the export from psd to png file**

{{< highlight csharp >}}
using Aspose.PSD;
using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.ImageOptions;
using System;

// Load a PSD file
string inputPath = "input.psd";
string outputPath = "output.png";

using (Image image = Image.Load(inputPath))
{
    // Export the whole canvas to PNG
    image.Save(outputPath, new PngOptions());
}

Console.WriteLine($"PSD exported to PNG: {outputPath}");
{{< /highlight >}}

**Advanced export with area selection**

{{< highlight csharp >}}
using Aspose.PSD;
using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.ImageOptions;
using System;

string inputPath = "input.psd";
string outputPath = "output-crop.png";

using (Image image = Image.Load(inputPath))
{
    // Export only a specific area of the image
    Rectangle area = new Rectangle(10, 10, 100, 100);
    image.Save(outputPath, new PngOptions(), area);
}

Console.WriteLine($"Cropped PSD exported to PNG: {outputPath}");
{{< /highlight >}}

**Export to stream**

{{< highlight csharp >}}
using Aspose.PSD;
using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.ImageOptions;
using System;
using System.IO;

string inputPath = "input.psd";

using (Image image = Image.Load(inputPath))
{
    // Export to a memory stream
    using (var outputStream = new MemoryStream())
    {
        image.Save(outputStream, new PngOptions());
        byte[] pngBytes = outputStream.ToArray();
        File.WriteAllBytes("output-stream.png", pngBytes);
    }
}

Console.WriteLine("PSD exported to PNG via stream");
{{< /highlight >}}
