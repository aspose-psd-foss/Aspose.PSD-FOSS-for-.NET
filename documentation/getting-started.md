# Getting Started

Aspose.PSD.FOSS is a lightweight open-source .NET library for loading, inspecting, editing a small subset of layer metadata, and saving PSD/PSB files without rendering.

## What the Library Is For

Use Aspose.PSD.FOSS when you need to inspect PSD/PSB structure, read supported metadata, make small structural edits, and save the file back without rendering.

This library is intentionally narrow in scope. It does not render Photoshop documents, edit pixels, or expose the full commercial Aspose.PSD feature set.

## Requirements

- .NET 10 SDK to build the repository and run the samples.
- The library targets `netstandard2.1` and `net10.0` for consuming applications.

## Build the Package Locally

Build both library targets and create a local package:

```bash
dotnet build src/Aspose.PSD.FOSS/Aspose.PSD.FOSS.csproj -c Release
```

The build produces `Aspose.PSD.FOSS.1.0.0.nupkg` under `src/Aspose.PSD.FOSS/bin/Release/`, with `netstandard2.1` and `net10.0` assemblies.

From the repository root, replace the example project path and add the local package:

```bash
dotnet add path/to/YourProject.csproj package Aspose.PSD.FOSS --version 1.0.0 --source src/Aspose.PSD.FOSS/bin/Release
```

The separately versioned release package uses a `.nuspec` and release script; see [Build and Packaging](build-and-packaging.md).

## First 5 Minutes

The fastest way to understand the project is:

1. Load a PSD/PSB file.
2. Print document and layer metadata.
3. Change one supported layer property.
4. Save the result back without rendering.

## First Example

```csharp
using Aspose.PSD;
using Aspose.PSD.FileFormats.Core.Blending;
using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.FileFormats.Psd.Layers;

using var image = (PsdImage)Image.Load("input.psd");

Console.WriteLine(image.Width);
Console.WriteLine(image.Height);
Console.WriteLine(image.ChannelsCount);
Console.WriteLine(image.BitsPerChannel);
Console.WriteLine(image.ColorMode);
Console.WriteLine(image.Version);
Console.WriteLine(image.Compression);
Console.WriteLine(image.Layers.Length);

foreach (Layer layer in image.Layers)
{
    Console.WriteLine(layer.Name);
    Console.WriteLine(layer.Bounds);
    Console.WriteLine(layer.BlendModeKey);
    Console.WriteLine(layer.IsVisible);
    Console.WriteLine(layer.Opacity);
}
```

## Save After a Simple Change

```csharp
using Aspose.PSD;
using Aspose.PSD.FileFormats.Core.Blending;
using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.FileFormats.Psd.Layers;

using var image = (PsdImage)Image.Load("input.psd");
image.Layers[0].Name = "Updated layer";
image.Layers[0].IsVisible = false;
image.Layers[0].Opacity = 128;
image.Layers[0].BlendModeKey = BlendMode.Multiply;
image.Layers[0].Clipping = 1;
image.Layers[0].Left += 1;
image.Layers[0].Top += 1;
image.Layers[0].Bottom += 1;
image.Save("output.psd");
```

## What to Read Next

- Read the developer guide to see the full supported workflow surface.
- Read the limitations page before assuming support for broader Photoshop features.
- Run the sample projects for end-to-end examples of inspection, editing, and stream-based usage.
- Use the paired FOSS and NuGet sample projects when checking whether the same application source compiles against both libraries; each matching `Program.cs` must stay identical.

## Next Steps

- See the top-level README for a quick overview.
- See the developer guide for the supported PSD subset.
- Run the sample projects in the `samples/` folder for end-to-end examples.
- The stream and structural-editing samples write their default output files into the repository `tmp/` folder unless you pass an explicit output path.
