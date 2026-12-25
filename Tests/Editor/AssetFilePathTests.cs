using System.IO;
using NUnit.Framework;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class AssetFilePathTests
    {
        [Test]
        public void ResolvesAnAssetInThisPackageToItsFile()
        {
            var path = AssetFilePath.FromAssetPath("Packages/com.matcha-soft.road-asset-generator/package.json");

            Assert.That(Path.IsPathRooted(path), Is.True);
            Assert.That(path, Does.Not.Contain("\\"));
            Assert.That(path, Does.Exist);
        }

        [Test]
        public void ResolvesNoFileForATextureThatIsNotAnAsset()
        {
            var texture = new Texture2D(1, 1);
            try
            {
                Assert.That(AssetFilePath.FromTexture(texture), Is.Null);
            }
            finally
            {
                Object.DestroyImmediate(texture);
            }
        }
    }
}
