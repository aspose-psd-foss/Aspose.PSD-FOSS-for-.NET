# Aspose.PSD.FOSS Documentation

This documentation explains how to start using Aspose.PSD.FOSS, what the current product scope supports, and where to find runnable examples.

If you are new to the project, read these pages in order:

1. Getting Started — what the library is for and how to run the first example.
2. Basic PSD Operations — the supported workflows and public API shape.
3. Supported Features and Limitations — the exact scope boundaries.
4. Build and Packaging — target frameworks, local builds, and the versioned release process.

## Contents

- [Getting Started](getting-started.md)
- [Basic PSD Operations](developer-guide/basic-psd-operations.md)
- [Supported Features and Limitations](limitations.md)
- [Build and Packaging](build-and-packaging.md)
- [26.11 Release Notes](../release-notes/aspose-psd-foss-for-net-26-11-release-notes.md)

## Samples

Runnable sample projects are available in the repository `samples/` folder:

- `Aspose.PSD.FOSS.Samples.Basic`
- `Aspose.PSD.FOSS.Samples.Layers`
- `Aspose.PSD.FOSS.Samples.StructuralEditing`
- `Aspose.PSD.FOSS.Samples.Streams`
- `Aspose.PSD.NuGet.Samples.Basic`
- `Aspose.PSD.NuGet.Samples.Layers`
- `Aspose.PSD.NuGet.Samples.StructuralEditing`
- `Aspose.PSD.NuGet.Samples.Streams`

The FOSS samples reference this project, while the NuGet samples reference the official `Aspose.PSD` package. Matching FOSS and NuGet `Program.cs` files must always remain identical; only the project files should differ.

That parity guarantees shared sample source and workflow portability for the supported scenarios. It does not guarantee identical runtime values, binary output, or full behavioral parity with the commercial library.

These samples map to the main supported workflows:

- document inspection;
- layer inspection;
- structural layer editing;
- stream-based round trips.

Sample pairs:

| FOSS sample | NuGet sample |
|---|---|
| `Aspose.PSD.FOSS.Samples.Basic` | `Aspose.PSD.NuGet.Samples.Basic` |
| `Aspose.PSD.FOSS.Samples.Layers` | `Aspose.PSD.NuGet.Samples.Layers` |
| `Aspose.PSD.FOSS.Samples.StructuralEditing` | `Aspose.PSD.NuGet.Samples.StructuralEditing` |
| `Aspose.PSD.FOSS.Samples.Streams` | `Aspose.PSD.NuGet.Samples.Streams` |
