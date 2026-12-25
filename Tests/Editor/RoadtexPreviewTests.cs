using System.Linq;
using NUnit.Framework;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadtexPreviewTests
    {
        [TestCase(TextureResolution._512, TextureResolution._512, 512)]
        [TestCase(TextureResolution._4096, TextureResolution._4096, 512)]
        [TestCase(TextureResolution._4096, TextureResolution._512, 512)]
        [TestCase(TextureResolution._512, TextureResolution._4096, 64)]
        [TestCase(TextureResolution._1024, TextureResolution._2048, 256)]
        public void ScalesTheLongSideTo512PixelsAndKeepsTheProportions(
            TextureResolution side, TextureResolution otherSide, int expectedPixels)
        {
            Assert.That(RoadtexPreview.PixelsFor(side, otherSide), Is.EqualTo(expectedPixels));
        }

        [Test]
        public void RendersTheAlbedoMapInTheProportionsOfTheOutput()
        {
            RequireRoadtex();
            var config = RoadConfig.PresetMountainRoad_PassingOK();
            config.output.width = TextureResolution._2048;
            config.output.height = TextureResolution._512;

            var outcome = RoadtexPreview.RenderAlbedo(config, out var albedo);

            try
            {
                Assert.That(outcome.Problems, Is.Empty);
                Assert.That(albedo.width, Is.EqualTo(512));
                Assert.That(albedo.height, Is.EqualTo(128));
            }
            finally
            {
                Object.DestroyImmediate(albedo);
            }
        }

        [Test]
        public void ReturnsOnlyTheWarningsThatDoNotDependOnThePixelSizeOfThePreview()
        {
            RequireRoadtex();
            var config = RoadConfig.PresetMountainRoad_PassingOK();
            config.output.width = TextureResolution._512;
            config.output.height = TextureResolution._4096;
            config.lines[1].strokes[0].dashLengthMeters = 3f;
            config.lines[1].strokes[0].dashGapMeters = 4f;

            var outcome = RoadtexPreview.RenderAlbedo(config, out var albedo);

            Object.DestroyImmediate(albedo);
            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(
                outcome.Result.warnings.Select(warning => warning.code),
                Is.EqualTo(new[] { "dash-period-mismatch" }));
        }

        [Test]
        public void ReportsTheErrorsOfRoadtexWithoutRenderingAnything()
        {
            RequireRoadtex();
            var config = RoadConfig.PresetMountainRoad_PassingOK();
            config.output.textureLengthMeters = 0f;

            var outcome = RoadtexPreview.RenderAlbedo(config, out var albedo);

            Assert.That(outcome.Succeeded, Is.False);
            Assert.That(albedo, Is.Null);
            Assert.That(
                outcome.Problems.Select(problem => problem.Location),
                Is.EqualTo(new[] { "tileLengthMeters" }));
        }

        private static void RequireRoadtex()
        {
            Assume.That(
                RoadtexExecutable.TryLocate(out _, out var problems),
                () => string.Join("\n", problems));
        }
    }
}
