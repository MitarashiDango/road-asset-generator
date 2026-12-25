using System.IO;
using System.Linq;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadtexCliTests
    {
        // Diamond を削除する前に保存したアセットは、線種の値として 3 を持つ。
        private const LineType TypeSavedAsDiamond = (LineType)3;

        private static readonly TestCaseData[] BuiltInPresets =
        {
            new TestCaseData(RoadConfig.PresetMountainRoad_NoOvertaking()).SetName("MountainRoad_NoOvertaking"),
            new TestCaseData(RoadConfig.PresetMountainRoad_PassingOK()).SetName("MountainRoad_PassingOK"),
            new TestCaseData(RoadConfig.PresetFourLane()).SetName("FourLane"),
            new TestCaseData(RoadConfig.PresetNarrowLane15()).SetName("NarrowLane15"),
            new TestCaseData(RoadConfig.PresetSingleLane()).SetName("SingleLane"),
            new TestCaseData(RoadConfig.PresetNoLaneMarkings()).SetName("NoLaneMarkings"),
        };

        private string workDirectory;
        private string outputDirectory;

        [SetUp]
        public void RequireRoadtexAndCreateAWorkDirectory()
        {
            workDirectory = Path.GetFullPath(FileUtil.GetUniqueTempPathInProject()).Replace('\\', '/');
            outputDirectory = workDirectory + "/out";
            Assume.That(
                RoadtexExecutable.TryLocate(out _, out var problems),
                () => string.Join("\n", problems));
            Directory.CreateDirectory(workDirectory);
        }

        [TearDown]
        public void DeleteTheWorkDirectory()
        {
            FileUtil.DeleteFileOrDirectory(workDirectory);
        }

        [Test]
        public void ReadsTheVersionOfRoadtex()
        {
            var succeeded = RoadtexCli.TryReadVersion(out var version, out var problems);

            Assert.That(problems, Is.Empty);
            Assert.That(succeeded, Is.True);
            Assert.That(version.version, Is.Not.Empty);
            Assert.That(version.schemaVersion, Is.EqualTo(1));
        }

        [TestCaseSource(nameof(BuiltInPresets))]
        public void GeneratesEveryMapOfABuiltInPreset(RoadConfig preset)
        {
            var outcome = RoadtexCli.Generate(preset, OptionsFor(
                RoadtexGenerateOptions.AlbedoMap,
                RoadtexGenerateOptions.NormalMap,
                RoadtexGenerateOptions.MetallicSmoothnessMap,
                RoadtexGenerateOptions.AmbientOcclusionMap));

            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(outcome.Result.warnings, Is.Empty);
            Assert.That(outcome.Result.files.albedo, Does.Exist);
            Assert.That(outcome.Result.files.normal, Does.Exist);
            Assert.That(outcome.Result.files.metallicSmoothness, Does.Exist);
            Assert.That(outcome.Result.files.ao, Does.Exist);
        }

        [Test]
        public void GeneratesARoadThatUsesEveryOptionalSetting()
        {
            var wearMask = new Texture2D(4, 4);
            try
            {
                var wearMaskPath = workDirectory + "/wear mask.png";
                File.WriteAllBytes(wearMaskPath, wearMask.EncodeToPNG());
                var config = RoadConfig.PresetMountainRoad_PassingOK();
                config.lanes[0].surfaceTint = true;
                config.lanes[0].tireTrackOverride = true;
                config.lines[1].strokes[0].lineWeatheringOverride = true;
                config.lines[1].strokes[0].wearMask = wearMask;

                var outcome = RoadtexCli.Generate(
                    config, OptionsFor(RoadtexGenerateOptions.AlbedoMap), texture => wearMaskPath);

                Assert.That(outcome.Problems, Is.Empty);
                Assert.That(outcome.Result.warnings, Is.Empty);
                Assert.That(outcome.Result.files.albedo, Does.Exist);
            }
            finally
            {
                Object.DestroyImmediate(wearMask);
            }
        }

        [Test]
        public void ReturnsNoPathForAMapThatWasNotRequested()
        {
            var outcome = RoadtexCli.Generate(
                RoadConfig.PresetNoLaneMarkings(), OptionsFor(RoadtexGenerateOptions.AlbedoMap));

            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(outcome.Result.files.albedo, Does.Exist);
            Assert.That(outcome.Result.files.normal, Is.Null.Or.Empty);
            Assert.That(outcome.Result.files.metallicSmoothness, Is.Null.Or.Empty);
            Assert.That(outcome.Result.files.ao, Is.Null.Or.Empty);
        }

        [Test]
        public void WritesFilesNamedWithThePrefixIntoTheOutputDirectory()
        {
            var options = OptionsFor(RoadtexGenerateOptions.AlbedoMap);
            options.NamePrefix = "highway";

            var outcome = RoadtexCli.Generate(RoadConfig.PresetNoLaneMarkings(), options);

            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(outputDirectory + "/highway_albedo.png", Does.Exist);
        }

        [Test]
        public void ReturnsTheWarningsOfRoadtex()
        {
            var config = RoadConfig.PresetMountainRoad_PassingOK();
            config.lines[1].strokes[0].dashLengthMeters = 3f;
            config.lines[1].strokes[0].dashGapMeters = 4f;

            var outcome = RoadtexCli.Generate(config, OptionsFor(RoadtexGenerateOptions.AlbedoMap));

            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(outcome.Result.warnings.Count, Is.EqualTo(1));
            Assert.That(outcome.Result.warnings[0].code, Is.EqualTo("dash-period-mismatch"));
            Assert.That(outcome.Result.warnings[0].path, Is.EqualTo("lines[1].strokes[0]"));
            Assert.That(outcome.Result.warnings[0].message, Is.Not.Empty);
        }

        [Test]
        public void ReportsEveryErrorOfRoadtex()
        {
            var config = RoadConfig.PresetMountainRoad_PassingOK();
            config.output.textureLengthMeters = 0f;
            config.lines.RemoveAt(0);

            var outcome = RoadtexCli.Generate(config, OptionsFor(RoadtexGenerateOptions.AlbedoMap));

            Assert.That(outcome.Succeeded, Is.False);
            Assert.That(
                outcome.Problems.Select(problem => problem.Location),
                Is.EquivalentTo(new[] { "tileLengthMeters", "lines" }));
            Assert.That(outcome.Problems.Select(problem => problem.Message), Has.None.Empty);
        }

        [Test]
        public void ReportsAConfigThatCannotBeWrittenWithoutGeneratingAnything()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.lines[0].strokes[0].type = TypeSavedAsDiamond;

            var outcome = RoadtexCli.Generate(config, OptionsFor(RoadtexGenerateOptions.AlbedoMap));

            Assert.That(outcome.Succeeded, Is.False);
            Assert.That(outcome.Problems.Count, Is.EqualTo(1));
            Assert.That(outcome.Problems[0].Location, Is.EqualTo("lines[0].strokes[0].type"));
            Assert.That(outputDirectory, Does.Not.Exist);
        }

        [Test]
        public void KeepsExistingFilesUnlessOverwritingIsAllowed()
        {
            var options = OptionsFor(RoadtexGenerateOptions.AlbedoMap);
            RoadtexCli.Generate(RoadConfig.PresetNoLaneMarkings(), options);

            var outcome = RoadtexCli.Generate(RoadConfig.PresetNoLaneMarkings(), options);

            Assert.That(outcome.Succeeded, Is.False);
            Assert.That(outcome.Problems.Count, Is.EqualTo(1));
            Assert.That(outcome.Problems[0].Location, Is.EqualTo("--out-dir"));
        }

        [Test]
        public void ReplacesExistingFilesWhenOverwritingIsAllowed()
        {
            var options = OptionsFor(RoadtexGenerateOptions.AlbedoMap);
            RoadtexCli.Generate(RoadConfig.PresetNoLaneMarkings(), options);
            options.Overwrite = true;

            var outcome = RoadtexCli.Generate(RoadConfig.PresetNoLaneMarkings(), options);

            Assert.That(outcome.Problems, Is.Empty);
            Assert.That(outcome.Result.files.albedo, Does.Exist);
        }

        private RoadtexGenerateOptions OptionsFor(params string[] maps)
        {
            return new RoadtexGenerateOptions
            {
                OutputDirectory = outputDirectory,
                NamePrefix = "road",
                Width = 512,
                Height = 512,
                Maps = maps,
            };
        }
    }
}
