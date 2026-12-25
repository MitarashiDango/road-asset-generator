using System.Collections.Generic;
using System.Globalization;
using NUnit.Framework;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator.Tests
{
    public class RoadtexConfigJsonTests
    {
        // Diamond を削除する前に保存したアセットは、線種の値として 3 を持つ。
        private const LineType TypeSavedAsDiamond = (LineType)3;

        [Test]
        public void WritesEveryFieldOfARoadWithoutMarkings()
        {
            var json = Write(RoadConfig.PresetNoLaneMarkings());

            Assert.That(json, Is.EqualTo(
                "{\"schemaVersion\":1,\"tileLengthMeters\":10,\"seed\":42," +
                "\"surface\":{" +
                "\"color\":{\"source\":\"procedural\",\"baseColor\":\"#4A4844\"," +
                "\"brightSpeckAmount\":0.015,\"darkSpeckAmount\":0.008}," +
                "\"height\":{\"source\":\"noise\",\"style\":\"standard\",\"intensity\":1}," +
                "\"smoothness\":{\"source\":\"procedural\"}," +
                "\"ao\":{\"source\":\"procedural\"}}," +
                "\"leftShoulder\":{\"widthMeters\":0.25,\"tint\":0.04}," +
                "\"rightShoulder\":{\"widthMeters\":0.25,\"tint\":0.04}," +
                "\"lanes\":[{\"label\":\"Lane\",\"widthMeters\":4,\"tireTrackWearBoost\":0}]," +
                "\"lines\":[" +
                "{\"label\":\"Left Edge\",\"strokes\":[{\"type\":\"none\"}],\"spacingsMeters\":[]}," +
                "{\"label\":\"Right Edge\",\"strokes\":[{\"type\":\"none\"}],\"spacingsMeters\":[]}]," +
                "\"weathering\":{\"lineWear\":0.15,\"lineFade\":0.08,\"lineEdgeFade\":0.08," +
                "\"lineEdgeFadeWidthMillimeters\":8,\"tireTrackWear\":0,\"tireTrackMarkingWearStrength\":0.5," +
                "\"tireTrack\":{\"widthMeters\":1.08,\"spacingMeters\":1.7,\"color\":\"#0D0D0F\",\"opacity\":0.3}," +
                "\"wetSurface\":false,\"paintThicknessMillimeters\":3.5}}"));
        }

        [Test]
        public void WritesTheTileLengthAndTheSeedOfTheOutputConfig()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.output.textureLengthMeters = 12.5f;
            config.output.seed = -7;

            Assert.That(Write(config), Does.StartWith("{\"schemaVersion\":1,\"tileLengthMeters\":12.5,\"seed\":-7,"));
        }

        [Test]
        public void WritesTheProceduralColorAndTheNoiseHeightOfTheSurface()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.baseColor = new Color(232f / 255f, 168f / 255f, 32f / 255f);
            config.surface.brightSpeckAmount = 0.03f;
            config.surface.darkSpeckAmount = 0.02f;
            config.surface.noiseIntensity = 1.5f;

            Assert.That(Write(config), Does.Contain(
                "\"color\":{\"source\":\"procedural\",\"baseColor\":\"#E8A820\"," +
                "\"brightSpeckAmount\":0.03,\"darkSpeckAmount\":0.02}," +
                "\"height\":{\"source\":\"noise\",\"style\":\"standard\",\"intensity\":1.5}"));
        }

        [TestCase(NoiseStyle.Smooth, "smooth")]
        [TestCase(NoiseStyle.Standard, "standard")]
        [TestCase(NoiseStyle.Aggregate, "aggregate")]
        [TestCase(NoiseStyle.Coarse, "coarse")]
        [TestCase(NoiseStyle.Worn, "worn")]
        [TestCase(NoiseStyle.Concrete, "concrete")]
        public void WritesTheNoiseStyleInLowerCase(NoiseStyle noiseStyle, string expectedStyle)
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.surface.noiseStyle = noiseStyle;

            Assert.That(Write(config), Does.Contain($"\"style\":\"{expectedStyle}\""));
        }

        [Test]
        public void WritesTheWidthAndTheTintOfEachShoulder()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.leftShoulder.widthMeters = 1.2f;
            config.leftShoulder.colorTint = -0.1f;
            config.rightShoulder.widthMeters = 0f;
            config.rightShoulder.colorTint = 0.5f;

            Assert.That(Write(config), Does.Contain(
                "\"leftShoulder\":{\"widthMeters\":1.2,\"tint\":-0.1}," +
                "\"rightShoulder\":{\"widthMeters\":0,\"tint\":0.5}"));
        }

        [Test]
        public void WritesTheSurfaceTintOfALaneWhenItIsEnabled()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.lanes[0].surfaceTint = true;
            config.lanes[0].surfaceTintColor = new Color(140f / 255f, 51f / 255f, 46f / 255f);
            config.lanes[0].surfaceTintStrength = 0.7f;

            Assert.That(Write(config), Does.Contain(
                "\"lanes\":[{\"label\":\"Lane\",\"widthMeters\":4," +
                "\"surfaceTint\":{\"color\":\"#8C332E\",\"strength\":0.7}," +
                "\"tireTrackWearBoost\":0}]"));
        }

        [Test]
        public void WritesTheTireTrackOfALaneWhenItIsOverridden()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.lanes[0].tireTrackWearBoost = 0.25f;
            config.lanes[0].tireTrackOverride = true;
            config.lanes[0].tireTrackWidthMeters = 0.9f;
            config.lanes[0].tireTrackSpacingMeters = 1.5f;
            config.lanes[0].tireTrackColor = Color.black;
            config.lanes[0].tireTrackOpacity = 0.5f;

            Assert.That(Write(config), Does.Contain(
                "\"lanes\":[{\"label\":\"Lane\",\"widthMeters\":4,\"tireTrackWearBoost\":0.25," +
                "\"tireTrack\":{\"widthMeters\":0.9,\"spacingMeters\":1.5,\"color\":\"#000000\",\"opacity\":0.5}}]"));
        }

        [Test]
        public void EscapesQuotesBackslashesAndControlCharactersInLabels()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.lanes[0].label = "Lane \"A\"\\1\n";

            Assert.That(Write(config), Does.Contain("\"label\":\"Lane \\\"A\\\"\\\\1\\u000a\""));
        }

        [Test]
        public void KeepsNonAsciiCharactersInLabels()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.lanes[0].label = "\u8ffd\u8d8a\u8eca\u7dda";

            Assert.That(Write(config), Does.Contain("\"label\":\"\u8ffd\u8d8a\u8eca\u7dda\""));
        }

        [Test]
        public void WritesASolidStrokeWithoutDashFields()
        {
            var stroke = new LineStyle { type = LineType.Solid, widthMeters = 0.2f, paintHeightFactor = 1.5f };

            Assert.That(Write(RoadWithOnlyLine(LineConfig.Single("Edge", stroke))), Does.Contain(
                "\"lines\":[{\"label\":\"Edge\",\"strokes\":[" +
                "{\"type\":\"solid\",\"color\":\"#FFFFFF\",\"widthMeters\":0.2,\"paintThicknessFactor\":1.5}]," +
                "\"spacingsMeters\":[]}]"));
        }

        [Test]
        public void WritesADashedStrokeWithItsDashFields()
        {
            var stroke = new LineStyle
            {
                type = LineType.Dashed,
                color = new Color(232f / 255f, 168f / 255f, 32f / 255f),
                dashLengthMeters = 3f,
                dashGapMeters = 2f,
                dashOffsetMeters = -0.5f,
            };

            Assert.That(Write(RoadWithOnlyLine(LineConfig.Single("Center", stroke))), Does.Contain(
                "\"strokes\":[{\"type\":\"dashed\"," +
                "\"dashLengthMeters\":3,\"dashGapMeters\":2,\"dashOffsetMeters\":-0.5," +
                "\"color\":\"#E8A820\",\"widthMeters\":0.15,\"paintThicknessFactor\":1}]"));
        }

        [Test]
        public void WritesOnlyTheTypeOfAStrokeThatIsNotDrawn()
        {
            var stroke = new LineStyle { type = LineType.None, lineWeatheringOverride = true };

            Assert.That(Write(RoadWithOnlyLine(LineConfig.Single("Edge", stroke))), Does.Contain(
                "\"strokes\":[{\"type\":\"none\"}]"));
        }

        [Test]
        public void WritesTheWeatheringOverrideOfAStrokeWhenItIsEnabled()
        {
            var stroke = new LineStyle
            {
                lineWeatheringOverride = true,
                wearOverrideValue = 0.6f,
                fadeOverrideValue = 0.25f,
            };

            Assert.That(Write(RoadWithOnlyLine(LineConfig.Single("Edge", stroke))), Does.Contain(
                "\"paintThicknessFactor\":1,\"weatheringOverride\":{\"wear\":0.6,\"fade\":0.25}}]"));
        }

        [Test]
        public void ReportsAStrokeWhoseTypeIsNotAvailable()
        {
            var config = RoadWithOnlyLine(LineConfig.Double(
                "Center",
                new LineStyle { type = LineType.Solid },
                new LineStyle { type = TypeSavedAsDiamond },
                0.3f));

            var written = RoadtexConfigJson.TryWrite(config, texture => null, out var json, out var problems);

            Assert.That(written, Is.False);
            Assert.That(json, Is.Null);
            Assert.That(problems.Count, Is.EqualTo(1));
            Assert.That(problems[0].Location, Is.EqualTo("lines[0].strokes[1].type"));
            Assert.That(
                problems[0].Message,
                Is.EqualTo("line type 3 is not available; select another type"));
        }

        [Test]
        public void WritesTheSpacingBetweenEachPairOfAdjacentStrokes()
        {
            var line = new LineConfig
            {
                strokes = { new LineStyle(), new LineStyle(), new LineStyle() },
                spacingsMeters = { 0.3f, 0.45f },
            };

            Assert.That(Write(RoadWithOnlyLine(line)), Does.Contain("\"spacingsMeters\":[0.3,0.45]}]"));
        }

        [Test]
        public void WritesZeroForASpacingThatIsNotSet()
        {
            var line = new LineConfig
            {
                strokes = { new LineStyle(), new LineStyle(), new LineStyle() },
                spacingsMeters = { 0.3f },
            };

            Assert.That(Write(RoadWithOnlyLine(line)), Does.Contain("\"spacingsMeters\":[0.3,0]}]"));
        }

        [Test]
        public void WritesZeroForANegativeSpacing()
        {
            var line = new LineConfig
            {
                strokes = { new LineStyle(), new LineStyle() },
                spacingsMeters = { -0.3f },
            };

            Assert.That(Write(RoadWithOnlyLine(line)), Does.Contain("\"spacingsMeters\":[0]}]"));
        }

        [Test]
        public void OmitsSpacingsThatFollowTheLastStroke()
        {
            var line = new LineConfig
            {
                strokes = { new LineStyle(), new LineStyle() },
                spacingsMeters = { 0.3f, 0.45f },
            };

            Assert.That(Write(RoadWithOnlyLine(line)), Does.Contain("\"spacingsMeters\":[0.3]}]"));
        }

        [Test]
        public void WritesNoSpacingForALineWithASingleStroke()
        {
            var line = new LineConfig
            {
                strokes = { new LineStyle() },
                spacingsMeters = { 0.3f },
            };

            Assert.That(Write(RoadWithOnlyLine(line)), Does.Contain("\"spacingsMeters\":[]}]"));
        }

        [Test]
        public void WritesNoSpacingForALineWithoutStrokes()
        {
            Assert.That(
                Write(RoadWithOnlyLine(new LineConfig())),
                Does.Contain("\"strokes\":[],\"spacingsMeters\":[]}]"));
        }

        [TestCase(WearMaskTiling.StretchAlongV, "12.5")]
        [TestCase(WearMaskTiling.RepeatAlongV, "2.5")]
        public void WritesTheWearMaskOfAStrokeWithTheLengthThatOneImageCovers(
            WearMaskTiling tiling, string expectedLengthMeters)
        {
            var wearMask = new Texture2D(1, 1);
            try
            {
                var config = RoadWithOnlyLine(LineConfig.Single("Edge", new LineStyle
                {
                    wearMask = wearMask,
                    wearMaskStrength = 0.6f,
                    wearMaskTiling = tiling,
                    wearMaskTileLengthMeters = 2.5f,
                }));
                config.output.textureLengthMeters = 12.5f;

                RoadtexConfigJson.TryWrite(
                    config, texture => "C:/Project/Assets/Masks/wear.png", out var json, out var problems);

                Assert.That(problems, Is.Empty);
                Assert.That(json, Does.Contain(
                    "\"paintThicknessFactor\":1,\"wearMask\":{" +
                    "\"image\":{\"path\":\"C:/Project/Assets/Masks/wear.png\"," +
                    "\"channel\":\"luminance\",\"invert\":false}," +
                    $"\"strength\":0.6,\"lengthMeters\":{expectedLengthMeters}}}}}]"));
            }
            finally
            {
                Object.DestroyImmediate(wearMask);
            }
        }

        [Test]
        public void OmitsAWearMaskThatHasNoStrength()
        {
            var wearMask = new Texture2D(1, 1);
            try
            {
                var stroke = new LineStyle { wearMask = wearMask, wearMaskStrength = 0f };

                Assert.That(
                    Write(RoadWithOnlyLine(LineConfig.Single("Edge", stroke))),
                    Does.Not.Contain("wearMask"));
            }
            finally
            {
                Object.DestroyImmediate(wearMask);
            }
        }

        [Test]
        public void ReportsAWearMaskThatIsNotSavedAsAFile()
        {
            var wearMask = new Texture2D(1, 1) { name = "Generated Mask" };
            try
            {
                var config = RoadWithOnlyLine(LineConfig.Single("Edge", new LineStyle { wearMask = wearMask }));

                var written = RoadtexConfigJson.TryWrite(config, texture => null, out var json, out var problems);

                Assert.That(written, Is.False);
                Assert.That(json, Is.Null);
                Assert.That(problems.Count, Is.EqualTo(1));
                Assert.That(problems[0].Location, Is.EqualTo("lines[0].strokes[0].wearMask.image.path"));
                Assert.That(
                    problems[0].Message,
                    Is.EqualTo("texture \"Generated Mask\" is not saved as a file"));
            }
            finally
            {
                Object.DestroyImmediate(wearMask);
            }
        }

        [Test]
        public void WritesTheWeatheringOfTheRoad()
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.weathering = new WeatheringConfig
            {
                lineWear = 0.5f,
                lineFade = 0.25f,
                lineEdgeFade = 0.75f,
                lineEdgeFadeWidthMillimeters = 12.5f,
                tireTrackWear = 0.4f,
                tireTrackMarkingWearStrength = 0.9f,
                defaultTireTrackWidthMeters = 0.9f,
                defaultTireTrackSpacingMeters = 1.5f,
                defaultTireTrackColor = Color.white,
                defaultTireTrackOpacity = 0.5f,
                wetSurface = true,
                paintHeightStrength = 2f,
            };

            Assert.That(Write(config), Does.EndWith(
                "\"weathering\":{\"lineWear\":0.5,\"lineFade\":0.25,\"lineEdgeFade\":0.75," +
                "\"lineEdgeFadeWidthMillimeters\":12.5,\"tireTrackWear\":0.4,\"tireTrackMarkingWearStrength\":0.9," +
                "\"tireTrack\":{\"widthMeters\":0.9,\"spacingMeters\":1.5,\"color\":\"#FFFFFF\",\"opacity\":0.5}," +
                "\"wetSurface\":true,\"paintThicknessMillimeters\":7}}"));
        }

        [Test]
        public void WritesNumbersWithADecimalPointInACultureThatUsesADecimalComma()
        {
            var previousCulture = CultureInfo.CurrentCulture;
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            try
            {
                Assert.That(Write(RoadConfig.PresetNoLaneMarkings()), Does.Contain("\"tint\":0.04"));
            }
            finally
            {
                CultureInfo.CurrentCulture = previousCulture;
            }
        }

        private static string Write(RoadConfig config)
        {
            RoadtexConfigJson.TryWrite(config, texture => null, out var json, out var problems);
            Assert.That(problems, Is.Empty);
            return json;
        }

        private static RoadConfig RoadWithOnlyLine(LineConfig line)
        {
            var config = RoadConfig.PresetNoLaneMarkings();
            config.lines = new List<LineConfig> { line };
            return config;
        }
    }
}
