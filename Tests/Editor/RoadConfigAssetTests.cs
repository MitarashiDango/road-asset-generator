using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadConfigAssetTests
    {
        private const string RoadConfigAssetScriptGuid = "8887571093defaf4885e7cc1629cbb86";

        private string folder;

        [SetUp]
        public void CreateAFolderForTheAsset()
        {
            folder = AssetDatabase.GenerateUniqueAssetPath("Assets/RoadConfigAssetTests");
            AssetDatabase.CreateFolder("Assets", Path.GetFileName(folder));
        }

        [TearDown]
        public void DeleteTheFolder()
        {
            AssetDatabase.DeleteAsset(folder);
        }

        [Test]
        public void ReadsTheSurfaceOfAnAssetSavedWhenItWasNamedAsphalt()
        {
            var asset = ImportAssetWithConfig(
                "    asphalt:\n" +
                "      baseColor: {r: 0.25, g: 0.5, b: 0.75, a: 1}\n" +
                "      noiseStyle: 4\n" +
                "      noiseIntensity: 1.5\n" +
                "      brightSpeckAmount: 0.03\n" +
                "      darkSpeckAmount: 0.02\n");

            var surface = asset.config.surface;
            Assert.That(surface.baseColor, Is.EqualTo(new Color(0.25f, 0.5f, 0.75f, 1f)));
            Assert.That(surface.noiseStyle, Is.EqualTo(NoiseStyle.Worn));
            Assert.That(surface.noiseIntensity, Is.EqualTo(1.5f));
            Assert.That(surface.brightSpeckAmount, Is.EqualTo(0.03f));
            Assert.That(surface.darkSpeckAmount, Is.EqualTo(0.02f));
        }

        [Test]
        public void UsesTheDefaultImageLayoutForAnAssetSavedBeforeImagesWereSupported()
        {
            var asset = ImportAssetWithConfig(
                "    asphalt:\n" +
                "      noiseIntensity: 1.5\n");

            var surface = asset.config.surface;
            Assert.That(surface.imageSizeUMeters, Is.EqualTo(2f));
            Assert.That(surface.imageSizeVMeters, Is.EqualTo(2f));
            Assert.That(surface.seamBlendU, Is.True);
            Assert.That(surface.seamBlendV, Is.True);
            Assert.That(surface.seamBlendOverlapRatio, Is.EqualTo(0.15f));
        }

        [Test]
        public void UsesTheFormerFixedWidthOfTheLineEdgeFadeForAnAssetSavedWithoutIt()
        {
            var asset = ImportAssetWithConfig(
                "    weathering:\n" +
                "      lineEdgeFade: 0.5\n");

            Assert.That(asset.config.weathering.lineEdgeFade, Is.EqualTo(0.5f));
            Assert.That(asset.config.weathering.lineEdgeFadeWidthMillimeters, Is.EqualTo(8f));
        }

        private RoadConfigAsset ImportAssetWithConfig(string configYaml)
        {
            var path = folder + "/Saved.asset";
            File.WriteAllText(
                AssetFilePath.FromAssetPath(path),
                "%YAML 1.1\n" +
                "%TAG !u! tag:unity3d.com,2011:\n" +
                "--- !u!114 &11400000\n" +
                "MonoBehaviour:\n" +
                "  m_ObjectHideFlags: 0\n" +
                "  m_CorrespondingSourceObject: {fileID: 0}\n" +
                "  m_PrefabInstance: {fileID: 0}\n" +
                "  m_PrefabAsset: {fileID: 0}\n" +
                "  m_GameObject: {fileID: 0}\n" +
                "  m_Enabled: 1\n" +
                "  m_EditorHideFlags: 0\n" +
                $"  m_Script: {{fileID: 11500000, guid: {RoadConfigAssetScriptGuid}, type: 3}}\n" +
                "  m_Name: Saved\n" +
                "  m_EditorClassIdentifier: \n" +
                "  config:\n" +
                configYaml);
            AssetDatabase.ImportAsset(path);
            return AssetDatabase.LoadAssetAtPath<RoadConfigAsset>(path);
        }
    }
}
