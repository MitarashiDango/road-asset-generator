using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadtexSurfaceJsonTests
    {
        private readonly List<Texture2D> textures = new List<Texture2D>();

        [TearDown]
        public void DestroyTheTextures()
        {
            foreach (var texture in textures)
            {
                Object.DestroyImmediate(texture);
            }
            textures.Clear();
        }

        [Test]
        public void WritesTheColorImageWithItsFlatteningAndTheLayoutOfTheImages()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.colorSource = SurfaceColorSource.Image;
            config.surface.colorImage = NewTexture("color");
            config.surface.flattenStrength = 0.5f;
            config.surface.flattenRadiusRatio = 0.125f;
            config.surface.imageSizeUMeters = 2.5f;
            config.surface.imageSizeVMeters = 5f;
            config.surface.seamBlendU = false;
            config.surface.seamBlendV = true;
            config.surface.seamBlendOverlapRatio = 0.25f;

            Assert.That(Write(config), Does.Contain(
                "\"surface\":{" +
                "\"imageSizeMeters\":{\"u\":2.5,\"v\":5}," +
                "\"seamBlend\":{\"u\":false,\"v\":true,\"overlapRatio\":0.25}," +
                "\"color\":{\"source\":\"image\",\"image\":{\"path\":\"C:/Project/Assets/Ground/color.png\"}," +
                "\"flatten\":{\"strength\":0.5,\"radiusRatio\":0.125}}," +
                "\"height\":{\"source\":\"noise\""));
        }

        [Test]
        public void WritesTheHeightImageWithItsRange()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.heightSource = SurfaceHeightSource.Image;
            config.surface.heightImage = new ChannelImage
            {
                texture = NewTexture("height"),
                channel = ImageChannel.R,
                invert = true,
            };
            config.surface.heightRangeMillimeters = 3.5f;

            Assert.That(Write(config), Does.Contain(
                "\"height\":{\"source\":\"image\"," +
                "\"image\":{\"path\":\"C:/Project/Assets/Ground/height.png\",\"channel\":\"r\",\"invert\":true}," +
                "\"rangeMillimeters\":3.5}"));
        }

        [Test]
        public void WritesAHeightEstimatedFromTheLuminanceOfTheColorImage()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.colorSource = SurfaceColorSource.Image;
            config.surface.colorImage = NewTexture("color");
            config.surface.heightSource = SurfaceHeightSource.Luminance;
            config.surface.heightRangeMillimeters = 1.5f;
            config.surface.invertLuminanceHeight = true;

            Assert.That(Write(config), Does.Contain(
                "\"height\":{\"source\":\"luminance\",\"rangeMillimeters\":1.5,\"invert\":true}"));
        }

        [Test]
        public void WritesOnlyTheSourceOfAFlatHeight()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.heightSource = SurfaceHeightSource.None;

            Assert.That(Write(config), Does.Contain("\"height\":{\"source\":\"none\"}"));
        }

        [Test]
        public void WritesTheSmoothnessImageAndTheAoImage()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.smoothnessSource = SurfaceValueSource.Image;
            config.surface.smoothnessImage = new ChannelImage
            {
                texture = NewTexture("roughness"),
                channel = ImageChannel.Luminance,
                invert = true,
            };
            config.surface.aoSource = SurfaceValueSource.Image;
            config.surface.aoImage = new ChannelImage { texture = NewTexture("mask"), channel = ImageChannel.G };

            Assert.That(Write(config), Does.Contain(
                "\"smoothness\":{\"source\":\"image\",\"image\":{" +
                "\"path\":\"C:/Project/Assets/Ground/roughness.png\",\"channel\":\"luminance\",\"invert\":true}}," +
                "\"ao\":{\"source\":\"image\",\"image\":{" +
                "\"path\":\"C:/Project/Assets/Ground/mask.png\",\"channel\":\"g\",\"invert\":false}}}"));
        }

        [TestCase(ImageChannel.Luminance, "luminance")]
        [TestCase(ImageChannel.R, "r")]
        [TestCase(ImageChannel.G, "g")]
        [TestCase(ImageChannel.B, "b")]
        [TestCase(ImageChannel.A, "a")]
        public void WritesTheChannelOfAnImageInLowerCase(ImageChannel channel, string expectedChannel)
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.aoSource = SurfaceValueSource.Image;
            config.surface.aoImage = new ChannelImage { texture = NewTexture("mask"), channel = channel };

            Assert.That(Write(config), Does.Contain($"\"channel\":\"{expectedChannel}\""));
        }

        [Test]
        public void WritesTheLayoutOfTheImagesWhenOnlyOneChannelUsesAnImage()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.aoSource = SurfaceValueSource.Image;
            config.surface.aoImage = new ChannelImage { texture = NewTexture("mask") };

            Assert.That(Write(config), Does.Contain(
                "\"surface\":{" +
                "\"imageSizeMeters\":{\"u\":2,\"v\":2}," +
                "\"seamBlend\":{\"u\":true,\"v\":true,\"overlapRatio\":0.15}," +
                "\"color\":{\"source\":\"procedural\""));
        }

        [Test]
        public void ReportsEveryChannelThatUsesAnImageWithoutSelectingOne()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.colorSource = SurfaceColorSource.Image;
            config.surface.heightSource = SurfaceHeightSource.Image;
            config.surface.smoothnessSource = SurfaceValueSource.Image;
            config.surface.aoSource = SurfaceValueSource.Image;

            var written = RoadtexConfigJson.TryWrite(config, PathInTheProject, out var json, out var problems);

            Assert.That(written, Is.False);
            Assert.That(json, Is.Null);
            Assert.That(problems.Count, Is.EqualTo(4));
            Assert.That(problems[0].Location, Is.EqualTo("surface.color.image.path"));
            Assert.That(problems[1].Location, Is.EqualTo("surface.height.image.path"));
            Assert.That(problems[2].Location, Is.EqualTo("surface.smoothness.image.path"));
            Assert.That(problems[3].Location, Is.EqualTo("surface.ao.image.path"));
            Assert.That(problems[0].Message, Is.EqualTo("no image is selected"));
        }

        [Test]
        public void ReportsASurfaceImageThatIsNotSavedAsAFile()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.colorSource = SurfaceColorSource.Image;
            config.surface.colorImage = NewTexture("Generated Color");

            var written = RoadtexConfigJson.TryWrite(config, texture => null, out var json, out var problems);

            Assert.That(written, Is.False);
            Assert.That(json, Is.Null);
            Assert.That(problems.Count, Is.EqualTo(1));
            Assert.That(problems[0].Location, Is.EqualTo("surface.color.image.path"));
            Assert.That(problems[0].Message, Is.EqualTo("texture \"Generated Color\" is not saved as a file"));
        }

        private Texture2D NewTexture(string name)
        {
            var texture = new Texture2D(1, 1) { name = name };
            textures.Add(texture);
            return texture;
        }

        private static string PathInTheProject(Texture2D texture)
        {
            return $"C:/Project/Assets/Ground/{texture.name}.png";
        }

        private static string Write(RoadConfig config)
        {
            RoadtexConfigJson.TryWrite(config, PathInTheProject, out var json, out var problems);
            Assert.That(problems, Is.Empty);
            return json;
        }
    }
}
