using NUnit.Framework;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadtexGenerateOptionsTests
    {
        [TestCase(true, true, true, new[] { "albedo", "normal", "metallic-smoothness", "ao" })]
        [TestCase(true, false, false, new[] { "albedo", "normal" })]
        [TestCase(false, true, false, new[] { "albedo", "metallic-smoothness" })]
        [TestCase(false, false, true, new[] { "albedo", "ao" })]
        [TestCase(false, false, false, new[] { "albedo" })]
        public void GeneratesTheAlbedoMapAndEveryMapEnabledInTheOutputConfig(
            bool generateNormal, bool generateMetallicSmoothness, bool generateAO, string[] expectedMaps)
        {
            var output = new OutputConfig
            {
                generateNormal = generateNormal,
                generateMetallicSmoothness = generateMetallicSmoothness,
                generateAO = generateAO,
            };

            var options = RoadtexGenerateOptions.FromOutputConfig(output, "C:/Project/Assets/RoadTextures", "road");

            Assert.That(options.Maps, Is.EqualTo(expectedMaps));
        }

        [Test]
        public void TakesTheSizeFromTheOutputConfigAndKeepsTheGivenDirectoryAndNamePrefix()
        {
            var output = new OutputConfig { width = TextureResolution._2048, height = TextureResolution._512 };

            var options = RoadtexGenerateOptions.FromOutputConfig(output, "C:/Project/Assets/RoadTextures", "highway");

            Assert.That(options.OutputDirectory, Is.EqualTo("C:/Project/Assets/RoadTextures"));
            Assert.That(options.NamePrefix, Is.EqualTo("highway"));
            Assert.That(options.Width, Is.EqualTo(2048));
            Assert.That(options.Height, Is.EqualTo(512));
            Assert.That(options.Overwrite, Is.False);
        }

        [Test]
        public void PassesEachOptionToRoadtexAsASingleArgument()
        {
            var options = new RoadtexGenerateOptions
            {
                OutputDirectory = "C:/Project/Assets/Road Textures",
                NamePrefix = "-h",
                Width = 2048,
                Height = 1024,
                Maps = new[] { "albedo", "normal" },
            };

            Assert.That(options.ToArguments("C:/Temp/config.json"), Is.EqualTo(new[]
            {
                "generate",
                "--config=C:/Temp/config.json",
                "--out-dir=C:/Project/Assets/Road Textures",
                "--name-prefix=-h",
                "--width=2048",
                "--height=1024",
                "--maps=albedo,normal",
            }));
        }

        [Test]
        public void AllowsRoadtexToOverwriteFilesWhenRequested()
        {
            var options = new RoadtexGenerateOptions
            {
                OutputDirectory = "C:/Out",
                NamePrefix = "road",
                Width = 512,
                Height = 512,
                Maps = new[] { "albedo" },
                Overwrite = true,
            };

            Assert.That(options.ToArguments("C:/Temp/config.json"), Has.Member("--overwrite"));
        }
    }
}
