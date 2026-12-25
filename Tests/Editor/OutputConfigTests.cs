using NUnit.Framework;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class OutputConfigTests
    {
        private const string ConfigSavedBeforeWidthAndHeight = "{\"output\":{\"resolution\":2048}}";

        [Test]
        public void ReadsTheSquareResolutionOfAnOlderConfigAsTheWidthAndTheHeight()
        {
            var config = JsonUtility.FromJson<RoadConfig>(ConfigSavedBeforeWidthAndHeight);

            Assert.That(config.output.width, Is.EqualTo(TextureResolution._2048));
            Assert.That(config.output.height, Is.EqualTo(TextureResolution._2048));
        }

        [Test]
        public void KeepsAWidthAndAHeightChangedAfterReadingAnOlderConfig()
        {
            var config = JsonUtility.FromJson<RoadConfig>(ConfigSavedBeforeWidthAndHeight);
            config.output.width = TextureResolution._512;
            config.output.height = TextureResolution._1024;

            var reloaded = JsonUtility.FromJson<RoadConfig>(JsonUtility.ToJson(config));

            Assert.That(reloaded.output.width, Is.EqualTo(TextureResolution._512));
            Assert.That(reloaded.output.height, Is.EqualTo(TextureResolution._1024));
        }

        [Test]
        public void KeepsAWidthAndAHeightThatDiffer()
        {
            var config = new RoadConfig();
            config.output.width = TextureResolution._4096;
            config.output.height = TextureResolution._512;

            var reloaded = JsonUtility.FromJson<RoadConfig>(JsonUtility.ToJson(config));

            Assert.That(reloaded.output.width, Is.EqualTo(TextureResolution._4096));
            Assert.That(reloaded.output.height, Is.EqualTo(TextureResolution._512));
        }
    }
}
