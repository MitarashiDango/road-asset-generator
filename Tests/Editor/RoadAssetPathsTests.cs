using NUnit.Framework;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadAssetPathsTests
    {
        [Test]
        public void NamesEveryAssetWithTheOutputFolderAndTheNamePrefix()
        {
            var output = new OutputConfig { outputFolder = "Assets/Roads/Highway", namePrefix = "highway" };

            var paths = RoadAssetPaths.FromOutputConfig(output);

            Assert.That(paths.Folder, Is.EqualTo("Assets/Roads/Highway"));
            Assert.That(paths.NamePrefix, Is.EqualTo("highway"));
            Assert.That(paths.Albedo, Is.EqualTo("Assets/Roads/Highway/highway_albedo.png"));
            Assert.That(paths.Normal, Is.EqualTo("Assets/Roads/Highway/highway_normal.png"));
            Assert.That(
                paths.MetallicSmoothness, Is.EqualTo("Assets/Roads/Highway/highway_metallicSmoothness.png"));
            Assert.That(paths.AmbientOcclusion, Is.EqualTo("Assets/Roads/Highway/highway_ao.png"));
            Assert.That(paths.Material, Is.EqualTo("Assets/Roads/Highway/highway_material.mat"));
        }

        [TestCase(null)]
        [TestCase("")]
        public void UsesTheAssetsFolderWhenNoOutputFolderIsSet(string outputFolder)
        {
            var output = new OutputConfig { outputFolder = outputFolder, namePrefix = "highway" };

            var paths = RoadAssetPaths.FromOutputConfig(output);

            Assert.That(paths.Folder, Is.EqualTo("Assets"));
            Assert.That(paths.Albedo, Is.EqualTo("Assets/highway_albedo.png"));
        }

        [TestCase(null)]
        [TestCase("")]
        public void UsesTheNamePrefixRoadWhenNoNamePrefixIsSet(string namePrefix)
        {
            var output = new OutputConfig { outputFolder = "Assets/Roads", namePrefix = namePrefix };

            var paths = RoadAssetPaths.FromOutputConfig(output);

            Assert.That(paths.NamePrefix, Is.EqualTo("road"));
            Assert.That(paths.Albedo, Is.EqualTo("Assets/Roads/road_albedo.png"));
        }

        [Test]
        public void NamesOnlyTheAlbedoMapWhenEveryOptionalOutputIsDisabled()
        {
            var output = new OutputConfig
            {
                outputFolder = "Assets/Roads",
                namePrefix = "road",
                generateNormal = false,
                generateMetallicSmoothness = false,
                generateAO = false,
                generateMaterial = false,
            };

            var paths = RoadAssetPaths.FromOutputConfig(output);

            Assert.That(paths.Normal, Is.Null);
            Assert.That(paths.MetallicSmoothness, Is.Null);
            Assert.That(paths.AmbientOcclusion, Is.Null);
            Assert.That(paths.Material, Is.Null);
            Assert.That(paths.All, Is.EqualTo(new[] { "Assets/Roads/road_albedo.png" }));
        }

        [TestCase(true, false, false, false, "Assets/Roads/road_normal.png")]
        [TestCase(false, true, false, false, "Assets/Roads/road_metallicSmoothness.png")]
        [TestCase(false, false, true, false, "Assets/Roads/road_ao.png")]
        [TestCase(false, false, false, true, "Assets/Roads/road_material.mat")]
        public void ListsTheAlbedoMapAndEachEnabledOutput(
            bool generateNormal,
            bool generateMetallicSmoothness,
            bool generateAO,
            bool generateMaterial,
            string expectedPath)
        {
            var output = new OutputConfig
            {
                outputFolder = "Assets/Roads",
                namePrefix = "road",
                generateNormal = generateNormal,
                generateMetallicSmoothness = generateMetallicSmoothness,
                generateAO = generateAO,
                generateMaterial = generateMaterial,
            };

            var paths = RoadAssetPaths.FromOutputConfig(output);

            Assert.That(paths.All, Is.EqualTo(new[] { "Assets/Roads/road_albedo.png", expectedPath }));
        }

        [Test]
        public void ListsEveryAssetWhenEveryOutputIsEnabled()
        {
            var output = new OutputConfig { outputFolder = "Assets/Roads", namePrefix = "road" };

            var paths = RoadAssetPaths.FromOutputConfig(output);

            Assert.That(paths.All, Is.EqualTo(new[]
            {
                "Assets/Roads/road_albedo.png",
                "Assets/Roads/road_normal.png",
                "Assets/Roads/road_metallicSmoothness.png",
                "Assets/Roads/road_ao.png",
                "Assets/Roads/road_material.mat",
            }));
        }
    }
}
