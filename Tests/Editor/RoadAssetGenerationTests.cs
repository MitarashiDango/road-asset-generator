using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadAssetGenerationTests
    {
        private string rootFolder;
        private string outputFolder;
        private RoadConfig config;

        [SetUp]
        public void RequireRoadtexAndChooseAnOutputFolderThatDoesNotExist()
        {
            rootFolder = AssetDatabase.GenerateUniqueAssetPath("Assets/RoadAssetGenerationTests");
            outputFolder = rootFolder + "/Textures";
            Assume.That(
                RoadtexExecutable.TryLocate(out _, out var problems),
                () => string.Join("\n", problems));

            config = RoadConfig.PresetMountainRoad_PassingOK();
            config.output.outputFolder = outputFolder;
            config.output.namePrefix = "test";
            config.output.width = TextureResolution._512;
            config.output.height = TextureResolution._512;
            config.output.pipelineTarget = PipelineTarget.BuiltIn;
        }

        [TearDown]
        public void DeleteTheOutputFolder()
        {
            AssetDatabase.DeleteAsset(rootFolder);
        }

        [TestCase("test_albedo.png", TextureImporterType.Default, true)]
        [TestCase("test_normal.png", TextureImporterType.NormalMap, false)]
        [TestCase("test_metallicSmoothness.png", TextureImporterType.Default, false)]
        [TestCase("test_ao.png", TextureImporterType.Default, false)]
        public void ImportsEachMapWithTheSettingsOfItsKind(
            string fileName, TextureImporterType expectedType, bool expectedSrgb)
        {
            var outcome = RoadAssetGeneration.Run(config, false);

            Assert.That(outcome.Problems, Is.Empty);
            var importer = (TextureImporter)AssetImporter.GetAtPath(outputFolder + "/" + fileName);
            Assert.That(importer.textureType, Is.EqualTo(expectedType));
            Assert.That(importer.sRGBTexture, Is.EqualTo(expectedSrgb));
            Assert.That(importer.wrapModeU, Is.EqualTo(TextureWrapMode.Clamp));
            Assert.That(importer.wrapModeV, Is.EqualTo(TextureWrapMode.Repeat));
        }

        [Test]
        public void ImportsATextureLargerThanTheDefaultMaxSizeWithoutShrinkingIt()
        {
            config.output.width = TextureResolution._4096;
            config.output.height = TextureResolution._512;
            DisableEveryOptionalOutput();

            var outcome = RoadAssetGeneration.Run(config, false);

            Assert.That(outcome.Problems, Is.Empty);
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(outputFolder + "/test_albedo.png");
            Assert.That(albedo.width, Is.EqualTo(4096));
            Assert.That(albedo.height, Is.EqualTo(512));
        }

        [Test]
        public void CreatesAMaterialThatUsesEveryGeneratedMap()
        {
            var outcome = RoadAssetGeneration.Run(config, false);

            Assert.That(outcome.Problems, Is.Empty);
            var material = AssetDatabase.LoadAssetAtPath<Material>(outputFolder + "/test_material.mat");
            Assert.That(material.shader.name, Is.EqualTo("Standard"));
            Assert.That(
                AssetDatabase.GetAssetPath(material.GetTexture("_MainTex")),
                Is.EqualTo(outputFolder + "/test_albedo.png"));
            Assert.That(
                AssetDatabase.GetAssetPath(material.GetTexture("_BumpMap")),
                Is.EqualTo(outputFolder + "/test_normal.png"));
            Assert.That(
                AssetDatabase.GetAssetPath(material.GetTexture("_MetallicGlossMap")),
                Is.EqualTo(outputFolder + "/test_metallicSmoothness.png"));
            Assert.That(
                AssetDatabase.GetAssetPath(material.GetTexture("_OcclusionMap")),
                Is.EqualTo(outputFolder + "/test_ao.png"));
        }

        [Test]
        public void GeneratesOnlyTheAlbedoMapWhenEveryOptionalOutputIsDisabled()
        {
            DisableEveryOptionalOutput();

            var outcome = RoadAssetGeneration.Run(config, false);

            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(outputFolder + "/test_albedo.png", Does.Exist);
            Assert.That(outputFolder + "/test_normal.png", Does.Not.Exist);
            Assert.That(outputFolder + "/test_metallicSmoothness.png", Does.Not.Exist);
            Assert.That(outputFolder + "/test_ao.png", Does.Not.Exist);
            Assert.That(outputFolder + "/test_material.mat", Does.Not.Exist);
        }

        [Test]
        public void NamesTheAssetsRoadWhenNoNamePrefixIsSet()
        {
            config.output.namePrefix = string.Empty;
            DisableEveryOptionalOutput();

            var outcome = RoadAssetGeneration.Run(config, false);

            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(outputFolder + "/road_albedo.png", Does.Exist);
        }

        [Test]
        public void FindsNoExistingAssetBeforeTheFirstGeneration()
        {
            var paths = RoadAssetPaths.FromOutputConfig(config.output);

            Assert.That(RoadAssetGeneration.ExistingAssets(paths), Is.Empty);
        }

        [Test]
        public void FindsEveryAssetOfAnEarlierGeneration()
        {
            RoadAssetGeneration.Run(config, false);
            var paths = RoadAssetPaths.FromOutputConfig(config.output);

            Assert.That(RoadAssetGeneration.ExistingAssets(paths), Is.EqualTo(new[]
            {
                outputFolder + "/test_albedo.png",
                outputFolder + "/test_normal.png",
                outputFolder + "/test_metallicSmoothness.png",
                outputFolder + "/test_ao.png",
                outputFolder + "/test_material.mat",
            }));
        }

        [Test]
        public void KeepsTheAssetsOfAnEarlierGenerationUnlessOverwritingIsAllowed()
        {
            RoadAssetGeneration.Run(config, false);
            config.output.width = TextureResolution._1024;

            var outcome = RoadAssetGeneration.Run(config, false);

            Assert.That(outcome.Succeeded, Is.False);
            Assert.That(
                outcome.Problems.Select(problem => problem.Location),
                Is.EqualTo(new[] { "--out-dir", "--out-dir", "--out-dir", "--out-dir" }));
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(outputFolder + "/test_albedo.png");
            Assert.That(albedo.width, Is.EqualTo(512));
        }

        [Test]
        public void ReplacesTheAssetsOfAnEarlierGenerationWhenOverwritingIsAllowed()
        {
            RoadAssetGeneration.Run(config, false);
            config.output.width = TextureResolution._1024;

            var outcome = RoadAssetGeneration.Run(config, true);

            Assert.That(outcome.Problems, Is.Empty);
            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(outputFolder + "/test_albedo.png");
            Assert.That(albedo.width, Is.EqualTo(1024));
        }

        [Test]
        public void ReturnsTheWarningsOfRoadtex()
        {
            config.lines[1].strokes[0].dashLengthMeters = 3f;
            config.lines[1].strokes[0].dashGapMeters = 4f;

            var outcome = RoadAssetGeneration.Run(config, false);

            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(
                outcome.Result.warnings.Select(warning => warning.code),
                Is.EqualTo(new[] { "dash-period-mismatch" }));
        }

        [Test]
        public void GeneratesARoadWhoseSurfaceUsesImagesInTheProject()
        {
            var images = RoadAssetGeneration.Run(config, false);
            Assume.That(images.Problems, Is.Empty);
            config.surface.colorSource = SurfaceColorSource.Image;
            config.surface.colorImage = AssetDatabase.LoadAssetAtPath<Texture2D>(outputFolder + "/test_albedo.png");
            config.surface.heightSource = SurfaceHeightSource.Luminance;
            config.surface.smoothnessSource = SurfaceValueSource.Image;
            config.surface.smoothnessImage = new ChannelImage
            {
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(outputFolder + "/test_metallicSmoothness.png"),
                channel = ImageChannel.A,
            };
            config.surface.aoSource = SurfaceValueSource.Image;
            config.surface.aoImage = new ChannelImage
            {
                texture = AssetDatabase.LoadAssetAtPath<Texture2D>(outputFolder + "/test_ao.png"),
            };
            config.output.namePrefix = "fromImages";

            var outcome = RoadAssetGeneration.Run(config, false);

            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(outcome.Result.warnings, Is.Empty);
            Assert.That(outputFolder + "/fromImages_albedo.png", Does.Exist);
        }

        [Test]
        public void ReportsTheErrorsOfRoadtexWithoutCreatingAnyTextureOrMaterial()
        {
            config.output.textureLengthMeters = 0f;

            var outcome = RoadAssetGeneration.Run(config, false);

            Assert.That(outcome.Succeeded, Is.False);
            Assert.That(
                outcome.Problems.Select(problem => problem.Location),
                Is.EqualTo(new[] { "tileLengthMeters" }));
            Assert.That(outputFolder + "/test_albedo.png", Does.Not.Exist);
            Assert.That(outputFolder + "/test_material.mat", Does.Not.Exist);
        }

        private void DisableEveryOptionalOutput()
        {
            config.output.generateNormal = false;
            config.output.generateMetallicSmoothness = false;
            config.output.generateAO = false;
            config.output.generateMaterial = false;
        }
    }
}
