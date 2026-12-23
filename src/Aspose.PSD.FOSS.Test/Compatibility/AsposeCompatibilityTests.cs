using Aspose.PSD.CoreExceptions;
using Aspose.PSD.FileFormats.Core.Blending;
using Aspose.PSD.FileFormats.Psd;
using Aspose.PSD.FileFormats.Psd.Layers;
using Aspose.PSD.ImageOptions;
using NUnit.Framework;
using System;
using System.IO;
using System.Linq;

namespace Aspose.PSD.FOSS.Tests
{

    /// <summary>
    /// Contains source-compatibility tests for the documented Aspose.PSD API subset implemented by the FOSS package.
    /// </summary>
    public sealed class AsposeCompatibilityTests : PsdTestFixtureBase
    {
        /// <summary>
        /// Checks that PngOptions can be created without arguments and used as ImageOptionsBase.
        /// For each Save overload, checks parameter types and names, the return type and whether a derived
        /// class can override the method.
        /// </summary>
        /// <param name="destination">The type of the first argument, either a file path or a stream.</param>
        /// <param name="hasBounds">Whether the overload accepts an area to export.</param>
        /// <param name="isVirtual">Whether the official method is virtual.</param>
        [TestCase(typeof(string), false, true)]
        [TestCase(typeof(string), true, true)]
        [TestCase(typeof(Stream), false, false)]
        [TestCase(typeof(Stream), true, true)]
        public void Save_ExportOverloads_MatchOfficialContract(Type destination, bool hasBounds, bool isVirtual)
        {
            Assert.That(typeof(ImageOptionsBase).IsAbstract, Is.True);
            Assert.That(typeof(IDisposable).IsAssignableFrom(typeof(ImageOptionsBase)), Is.True);
            Assert.That(typeof(PngOptions).BaseType, Is.EqualTo(typeof(ImageOptionsBase)));
            Assert.That(typeof(PngOptions).GetConstructor(Type.EmptyTypes), Is.Not.Null);

            Type[] signature = hasBounds
                ? new[] { destination, typeof(ImageOptionsBase), typeof(Rectangle) }
                : new[] { destination, typeof(ImageOptionsBase) };
            var method = typeof(Image).GetMethod(nameof(Image.Save), signature);
            Assert.That(method, Is.Not.Null);
            Assert.That(method!.ReturnType, Is.EqualTo(typeof(void)));
            Assert.That(method.IsStatic, Is.False);
            Assert.That(method.IsAbstract, Is.False);
            Assert.That(method.IsFinal, Is.False);
            Assert.That(method.IsVirtual, Is.EqualTo(isVirtual));
            string[] names = destination == typeof(string)
                ? new[] { "filePath", "options", "boundsRectangle" }
                : new[] { "stream", "optionsBase", "boundsRectangle" };
            Assert.That(method.GetParameters().Select(parameter => parameter.Name), Is.EqualTo(names.Take(signature.Length)));
        }

        /// <summary>
        /// Calls all four export overloads by parameter name through Image and PsdImage, using both
        /// PngOptions and ImageOptionsBase variables. A null path or stream must cause ArgumentNullException.
        /// </summary>
        [Test]
        public void Save_NamedArguments_RejectNullDestinations()
        {
            using Image image = Image.Load(GetTestDataPath("test.psd"));
            var psd = (PsdImage)image;
            using var png = new PngOptions();
            ImageOptionsBase options = png;
            Rectangle bounds = image.Bounds;

            Assert.Throws<ArgumentNullException>(() => image.Save(filePath: null!, options: png));
            Assert.Throws<ArgumentNullException>(() => image.Save(filePath: null!, options: png, boundsRectangle: bounds));
            Assert.Throws<ArgumentNullException>(() => image.Save(stream: null!, optionsBase: png));
            Assert.Throws<ArgumentNullException>(() => image.Save(stream: null!, optionsBase: png, boundsRectangle: bounds));
            Assert.Throws<ArgumentNullException>(() => image.Save(filePath: null!, options: options));
            Assert.Throws<ArgumentNullException>(() => image.Save(filePath: null!, options: options, boundsRectangle: bounds));
            Assert.Throws<ArgumentNullException>(() => image.Save(stream: null!, optionsBase: options));
            Assert.Throws<ArgumentNullException>(() => image.Save(stream: null!, optionsBase: options, boundsRectangle: bounds));
            Assert.Throws<ArgumentNullException>(() => psd.Save(filePath: null!, options: png));
            Assert.Throws<ArgumentNullException>(() => psd.Save(filePath: null!, options: png, boundsRectangle: bounds));
            Assert.Throws<ArgumentNullException>(() => psd.Save(stream: null!, optionsBase: png));
            Assert.Throws<ArgumentNullException>(() => psd.Save(stream: null!, optionsBase: png, boundsRectangle: bounds));
            Assert.Throws<ArgumentNullException>(() => psd.Save(filePath: null!, options: options));
            Assert.Throws<ArgumentNullException>(() => psd.Save(filePath: null!, options: options, boundsRectangle: bounds));
            Assert.Throws<ArgumentNullException>(() => psd.Save(stream: null!, optionsBase: options));
            Assert.Throws<ArgumentNullException>(() => psd.Save(stream: null!, optionsBase: options, boundsRectangle: bounds));
        }

        /// <summary>
        /// Checks that a null options argument produces an error naming the correct parameter for each overload.
        /// A read-only stream must also be rejected. No file should appear and the writable stream should stay empty.
        /// </summary>
        [Test]
        public void Save_ExportOverloads_ValidateArgumentsBeforeWriting()
        {
            using Image image = Image.Load(GetTestDataPath("test.psd"));
            using var png = new PngOptions();
            using var stream = new MemoryStream();
            using var readOnly = new MemoryStream(Array.Empty<byte>(), writable: false);
            string path = GetPersistentArtifactPath(Path.GetRandomFileName());

            Assert.That(Assert.Throws<ArgumentNullException>(() => image.Save(path, null!))!.ParamName, Is.EqualTo("options"));
            Assert.That(Assert.Throws<ArgumentNullException>(() => image.Save(stream, null!))!.ParamName, Is.EqualTo("optionsBase"));
            Assert.Throws<ArgumentException>(() => image.Save(readOnly, png));

            Assert.That(stream.Length, Is.Zero);
            Assert.That(File.Exists(path), Is.False);
        }

        /// <summary>
        /// Checks a zero or negative dimension outside the special Rectangle.Empty case. The stream overload
        /// must throw ArgumentOutOfRangeException and the file overload must wrap it in ImageSaveException.
        /// Neither call may change existing data or create a new file.
        /// </summary>
        /// <param name="x">The left edge of the requested area.</param>
        /// <param name="y">The top edge of the requested area.</param>
        /// <param name="width">The requested width in pixels.</param>
        /// <param name="height">The requested height in pixels.</param>
        [TestCase(1, 0, 0, 1)]
        [TestCase(0, 1, 1, 0)]
        [TestCase(0, 0, -1, 1)]
        [TestCase(0, 0, 1, -1)]
        [TestCase(1, 1, 0, 0)]
        public void Save_InvalidExportSize_PreservesDestinations(int x, int y, int width, int height)
        {
            using Image image = Image.Load(GetTestDataPath("test.psd"));
            using var png = new PngOptions();
            var area = new Rectangle(x, y, width, height);
            string path = GetPersistentArtifactPath("existing.png");
            byte[] expected = { 1, 2, 3 };
            File.WriteAllBytes(path, expected);
            using var stream = new MemoryStream((byte[])expected.Clone());
            stream.Position = 1;

            string newPath = GetPersistentArtifactPath(Path.GetRandomFileName());
            Assert.Throws<ImageSaveException>(() => image.Save(newPath, png, area));
            Assert.That(File.Exists(newPath), Is.False);
            ImageException fileError = Assert.Throws<ImageSaveException>(() => image.Save(path, png, area))!;
            Assert.That(fileError.InnerException, Is.TypeOf<ArgumentOutOfRangeException>());
            Assert.That(((ArgumentOutOfRangeException)fileError.InnerException!).ParamName, Is.EqualTo("boundsRectangle"));
            var streamError = Assert.Throws<ArgumentOutOfRangeException>(() => image.Save(stream, png, area));
            Assert.That(streamError!.ParamName, Is.EqualTo("boundsRectangle"));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(expected));
            Assert.That(stream.Position, Is.EqualTo(1));
            Assert.That(stream.ToArray(), Is.EqualTo(expected));
        }

        /// <summary>
        /// Checks that Rectangle.Empty and areas extending beyond the canvas pass the size check.
        /// The test deliberately uses an unsupported format. Reaching NotSupportedException shows that
        /// the rectangle passed validation for both file and stream output.
        /// </summary>
        /// <param name="x">The left edge of the requested area.</param>
        /// <param name="y">The top edge of the requested area.</param>
        /// <param name="width">The requested width in pixels.</param>
        /// <param name="height">The requested height in pixels.</param>
        [TestCase(-1, 0, 1, 1)]
        [TestCase(0, -1, 1, 1)]
        [TestCase(100, 0, 1, 1)]
        [TestCase(0, 100, 1, 1)]
        [TestCase(int.MaxValue, 0, 2, 1)]
        [TestCase(0, int.MaxValue, 1, 2)]
        [TestCase(99, 99, 2, 2)]
        [TestCase(0, 0, 0, 0)]
        public void Save_ExportBounds_AllowAreasBeyondCanvas(int x, int y, int width, int height)
        {
            using Image image = Image.Load(GetTestDataPath("test.psd"));
            using var options = new UnsupportedImageOptions();
            using var stream = new MemoryStream();
            string path = GetPersistentArtifactPath(Path.GetRandomFileName());
            var area = new Rectangle(x, y, width, height);

            Assert.Throws<NotSupportedException>(() => image.Save(path, options, area));
            Assert.Throws<NotSupportedException>(() => image.Save(stream, options, area));
        }

        /// <summary>
        /// Requests an export format that FOSS cannot write. Both calls must throw NotSupportedException
        /// and leave the existing file, stream contents and stream position unchanged.
        /// </summary>
        [Test]
        public void Save_UnsupportedOptions_PreservesDestinations()
        {
            using Image image = Image.Load(GetTestDataPath("test.psd"));
            using var options = new UnsupportedImageOptions();
            string path = GetPersistentArtifactPath("existing.bin");
            byte[] expected = { 1, 2, 3 };
            File.WriteAllBytes(path, expected);
            using var stream = new MemoryStream((byte[])expected.Clone());
            stream.Position = 1;

            Assert.Throws<NotSupportedException>(() => image.Save(path, options));
            Assert.Throws<NotSupportedException>(() => image.Save(stream, options, image.Bounds));
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(expected));
            Assert.That(stream.Position, Is.EqualTo(1));
            Assert.That(stream.ToArray(), Is.EqualTo(expected));
        }

        /// <summary>
        /// Saves the document through the original one-argument methods, once to a file with a .png extension
        /// and once to a stream. Both outputs must match the original PSD byte for byte.
        /// </summary>
        [Test]
        public void Save_OneArgument_PreservesDocumentBytes()
        {
            string source = GetTestDataPath("test.psd");
            using Image image = Image.Load(source);
            var psd = (PsdImage)image;
            string path = GetPersistentArtifactPath("original.png");
            using var stream = new MemoryStream();
            byte[] expected = File.ReadAllBytes(source);

            image.Save(filePath: path);
            psd.Save(stream: stream);
            Assert.That(File.ReadAllBytes(path), Is.EqualTo(expected));
            Assert.That(stream.ToArray(), Is.EqualTo(expected));
        }

        /// <summary>
        /// Tests that official-style code can load a PSD through <see cref="Image.Load(string)"/> and cast it to <see cref="PsdImage"/>.
        /// </summary>
        [Test]
        public void ImageLoad_Official_ReturnsPsd()
        {
            using Image image = Image.Load(GetTestDataPath("test.psd"));
            var psdImage = (PsdImage)image;

            Assert.That(psdImage.Width, Is.EqualTo(100));
            Assert.That(psdImage.ChannelsCount, Is.EqualTo(3));
            Assert.That(psdImage.Layers, Has.Length.EqualTo(2));
        }

        /// <summary>
        /// Tests that official-style layer metadata access uses Aspose.PSD Rectangle and BlendMode types.
        /// </summary>
        [Test]
        public void Metadata_OfficialTypes_Reads()
        {
            using var image = (PsdImage)Image.Load(GetTestDataPath("test.psd"));
            Layer layer = image.Layers[0];

            Rectangle bounds = layer.Bounds;
            BlendMode blendModeKey = layer.BlendModeKey;

            Assert.That(bounds, Is.EqualTo(new Rectangle(0, 0, 100, 100)));
            Assert.That(blendModeKey, Is.EqualTo(BlendMode.Normal));
            Assert.That(layer.Opacity, Is.EqualTo(255));
            Assert.That(layer.IsVisible, Is.True);
        }

        /// <summary>
        /// Tests that official-style layer channel properties expose parsed channel metadata and reject unsupported channel rewrites.
        /// </summary>
        [Test]
        public void Channels_OfficialShape_ReadsOnly()
        {
            using var image = (PsdImage)Image.Load(GetTestDataPath("test.psd"));
            Layer layer = image.Layers[0];

            ChannelInformation[] channelInformation = layer.ChannelInformation;

            Assert.That(layer.ChannelsCount, Is.EqualTo(channelInformation.Length));
            Assert.That(channelInformation, Is.Not.Empty);
            Assert.That(channelInformation[0].Length, Is.GreaterThan(0));
            Assert.That(() => layer.ChannelInformation = channelInformation, Throws.TypeOf<NotSupportedException>());
        }

        /// <summary>
        /// Tests that official-style layer mask and blending range properties expose supported metadata and reject unsupported semantic rewrites.
        /// </summary>
        [Test]
        public void LayerMask_OfficialShape_Reads()
        {
            using var image = (PsdImage)Image.Load(GetTestDataPath("test.psd"));
            Layer layer = image.Layers[0];

            Assert.That(layer.LayerMaskData, Is.Null);
            Assert.That(layer.LayerBlendingRangesData.Length, Is.EqualTo(40));
            Assert.That(() => layer.LayerMaskData = null, Throws.TypeOf<NotSupportedException>());
            Assert.That(() => layer.LayerBlendingRangesData = new Aspose.PSD.FileFormats.Psd.Layers.LayerBlendingRangesData(), Throws.TypeOf<NotSupportedException>());
        }

        /// <summary>
        /// Tests that the Aspose.PSD-compatible rectangle value types expose mutable location and size members.
        /// </summary>
        [Test]
        public void Rectangle_MutableShape_Updates()
        {
            var rectangle = new Rectangle(new Point(10, 20), new Size(30, 40));

            rectangle.Location = new Point(15, 25);
            rectangle.Size = new Size(35, 45);
            rectangle.Right = 60;
            rectangle.Bottom = 80;

            Assert.That(rectangle.X, Is.EqualTo(15));
            Assert.That(rectangle.Y, Is.EqualTo(25));
            Assert.That(rectangle.Width, Is.EqualTo(45));
            Assert.That(rectangle.Height, Is.EqualTo(55));
            Assert.That(rectangle.Contains(new Point(30, 40)), Is.True);
            Assert.That(rectangle.IntersectsWith(Rectangle.FromLeftTopRightBottom(50, 70, 70, 90)), Is.True);

            rectangle.Offset(new Point(5, -5));
            rectangle.Inflate(new Size(1, 2));

            Assert.That(rectangle, Is.EqualTo(Rectangle.FromLeftTopRightBottom(19, 18, 66, 77)));
        }

        /// <summary>
        /// Tests that official-style PSD image setters compile and update the implemented structural metadata subset.
        /// </summary>
        [Test]
        public void ImageSetters_UpdateMetadata()
        {
            using var image = (PsdImage)Image.Load(GetTestDataPath("test.psd"));
            Layer[] layers = image.Layers;
            int version = image.Version;

            image.ColorMode = ColorModes.Rgb;
            image.Layers = layers;
            image.GlobalAngle = 45;
            image.Version = version;

            Assert.That(image.ColorMode, Is.EqualTo(ColorModes.Rgb));
            Assert.That(image.Layers, Has.Length.EqualTo(layers.Length));
            Assert.That(image.GlobalAngle, Is.EqualTo(45));
            Assert.That(image.Version, Is.EqualTo(version));
        }

        /// <summary>
        /// Tests that official-style PSD image resource and document state properties expose the supported compatibility subset.
        /// </summary>
        [Test]
        public void Resources_OfficialShape_Reads()
        {
            using var image = (PsdImage)Image.Load(GetTestDataPath("test.psd"));

            ResourceBlock[] imageResources = image.ImageResources;
            LayerResource[] globalLayerResources = image.GlobalLayerResources;
            GlobalLayerMaskInfo globalLayerMaskInfo = image.GlobalLayerMaskInfo;
            Layer? activeLayer = image.ActiveLayer;

            Assert.That(image.Size, Is.EqualTo(new Size(image.Width, image.Height)));
            Assert.That(imageResources, Is.Not.Empty);
            Assert.That(imageResources[0].ID, Is.Not.EqualTo(0));
            Assert.That(imageResources[0].DataSize, Is.GreaterThanOrEqualTo(0));
            Assert.That(globalLayerResources, Is.Empty);
            Assert.That(globalLayerMaskInfo, Is.Not.Null);
            Assert.That(activeLayer, Is.SameAs(image.Layers[0]));
            Assert.That(image.IsFlatten, Is.False);
            Assert.That(image.HasTransparencyData, Is.False);
            Assert.That(() => image.ImageResources = imageResources, Throws.TypeOf<NotSupportedException>());
            Assert.That(() => image.GlobalLayerResources = globalLayerResources, Throws.TypeOf<NotSupportedException>());
            Assert.That(() => image.ActiveLayer = activeLayer, Throws.TypeOf<NotSupportedException>());
            Assert.That(() => image.HasTransparencyData = true, Throws.TypeOf<NotSupportedException>());
        }

        /// <summary>
        /// Tests that official-style layer mutation and save flow works through the implemented compatibility subset.
        /// </summary>
        [Test]
        public void Save_OfficialMutation_Persists()
        {
            string outputFile = GetPersistentArtifactPath("official_style_layer_mutation.psd");

            using (var image = (PsdImage)Image.Load(GetTestDataPath("test.psd")))
            {
                image.Layers[0].Name = "Official style";
                image.Layers[0].Left = 10;
                image.Layers[0].Top = 20;
                image.Layers[0].Right = 40;
                image.Layers[0].Bottom = 60;
                image.Layers[0].BlendModeKey = BlendMode.Multiply;
                image.Save(outputFile);
            }

            using var reloaded = (PsdImage)Image.Load(outputFile);
            Assert.That(reloaded.Layers[0].Name, Is.EqualTo("Official style"));
            Assert.That(reloaded.Layers[0].Bounds, Is.EqualTo(new Rectangle(0, 0, 30, 40)));
            Assert.That(reloaded.Layers[0].Left, Is.EqualTo(10));
            Assert.That(reloaded.Layers[0].Top, Is.EqualTo(20));
            Assert.That(reloaded.Layers[0].Right, Is.EqualTo(40));
            Assert.That(reloaded.Layers[0].Bottom, Is.EqualTo(60));
            Assert.That(reloaded.Layers[0].BlendModeKey, Is.EqualTo(BlendMode.Multiply));
        }
    }
}
