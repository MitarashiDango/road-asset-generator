using System;
using System.Collections.Generic;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator
{
    internal sealed class RoadtexConfigJson
    {
        public const int SchemaVersion = 1;

        private const float PaintThicknessMillimetersPerStrength = 3.5f;
        private const float LineEdgeFadeWidthMillimeters = 8f;

        private readonly JsonWriter json = new JsonWriter();
        private readonly List<RoadtexProblem> problems = new List<RoadtexProblem>();
        private readonly RoadConfig config;
        private readonly Func<Texture2D, string> resolveImagePath;

        private RoadtexConfigJson(RoadConfig config, Func<Texture2D, string> resolveImagePath)
        {
            this.config = config;
            this.resolveImagePath = resolveImagePath;
        }

        public static bool TryWrite(
            RoadConfig config,
            Func<Texture2D, string> resolveImagePath,
            out string json,
            out IReadOnlyList<RoadtexProblem> problems)
        {
            var conversion = new RoadtexConfigJson(config, resolveImagePath);
            conversion.WriteRoad();
            problems = conversion.problems;
            json = conversion.problems.Count == 0 ? conversion.json.ToString() : null;
            return json != null;
        }

        private void WriteRoad()
        {
            json.BeginObject();
            json.Property("schemaVersion", SchemaVersion);
            json.Property("tileLengthMeters", config.output.textureLengthMeters);
            json.Property("seed", config.output.seed);
            json.Name("surface");
            WriteSurface(config.asphalt);
            json.Name("leftShoulder");
            WriteShoulder(config.leftShoulder);
            json.Name("rightShoulder");
            WriteShoulder(config.rightShoulder);

            json.Name("lanes");
            json.BeginArray();
            foreach (var lane in config.lanes)
            {
                WriteLane(lane);
            }
            json.EndArray();

            json.Name("lines");
            json.BeginArray();
            for (var i = 0; i < config.lines.Count; i++)
            {
                WriteLine(config.lines[i], $"lines[{i}]");
            }
            json.EndArray();

            json.Name("weathering");
            WriteWeathering(config.weathering);
            json.EndObject();
        }

        private void WriteSurface(AsphaltConfig asphalt)
        {
            json.BeginObject();

            json.Name("color");
            json.BeginObject();
            json.Property("source", "procedural");
            json.Property("baseColor", ToHexColor(asphalt.baseColor));
            json.Property("brightSpeckAmount", asphalt.brightSpeckAmount);
            json.Property("darkSpeckAmount", asphalt.darkSpeckAmount);
            json.EndObject();

            json.Name("height");
            json.BeginObject();
            json.Property("source", "noise");
            json.Property("style", asphalt.noiseStyle.ToString().ToLowerInvariant());
            json.Property("intensity", asphalt.noiseIntensity);
            json.EndObject();

            json.Name("smoothness");
            WriteProceduralChannel();
            json.Name("ao");
            WriteProceduralChannel();

            json.EndObject();
        }

        private void WriteProceduralChannel()
        {
            json.BeginObject();
            json.Property("source", "procedural");
            json.EndObject();
        }

        private void WriteShoulder(ShoulderConfig shoulder)
        {
            json.BeginObject();
            json.Property("widthMeters", shoulder.widthMeters);
            json.Property("tint", shoulder.colorTint);
            json.EndObject();
        }

        private void WriteLane(LaneConfig lane)
        {
            json.BeginObject();
            json.Property("label", lane.label);
            json.Property("widthMeters", lane.widthMeters);
            if (lane.surfaceTint)
            {
                json.Name("surfaceTint");
                json.BeginObject();
                json.Property("color", ToHexColor(lane.surfaceTintColor));
                json.Property("strength", lane.surfaceTintStrength);
                json.EndObject();
            }
            json.Property("tireTrackWearBoost", lane.tireTrackWearBoost);
            if (lane.tireTrackOverride)
            {
                json.Name("tireTrack");
                WriteTireTrack(
                    lane.tireTrackWidthMeters,
                    lane.tireTrackSpacingMeters,
                    lane.tireTrackColor,
                    lane.tireTrackOpacity);
            }
            json.EndObject();
        }

        private void WriteTireTrack(float widthMeters, float spacingMeters, Color color, float opacity)
        {
            json.BeginObject();
            json.Property("widthMeters", widthMeters);
            json.Property("spacingMeters", spacingMeters);
            json.Property("color", ToHexColor(color));
            json.Property("opacity", opacity);
            json.EndObject();
        }

        private void WriteLine(LineConfig line, string location)
        {
            json.BeginObject();
            json.Property("label", line.label);

            json.Name("strokes");
            json.BeginArray();
            for (var i = 0; i < line.strokes.Count; i++)
            {
                WriteStroke(line.strokes[i], $"{location}.strokes[{i}]");
            }
            json.EndArray();

            json.Name("spacingsMeters");
            json.BeginArray();
            for (var i = 0; i < line.strokes.Count - 1; i++)
            {
                json.Value(i < line.spacingsMeters.Count ? Mathf.Max(0f, line.spacingsMeters[i]) : 0f);
            }
            json.EndArray();

            json.EndObject();
        }

        private void WriteStroke(LineStyle stroke, string location)
        {
            json.BeginObject();
            switch (stroke.type)
            {
                case LineType.None:
                    json.Property("type", "none");
                    break;
                case LineType.Solid:
                    json.Property("type", "solid");
                    WritePaint(stroke, location);
                    break;
                case LineType.Dashed:
                    json.Property("type", "dashed");
                    json.Property("dashLengthMeters", stroke.dashLengthMeters);
                    json.Property("dashGapMeters", stroke.dashGapMeters);
                    json.Property("dashOffsetMeters", stroke.dashOffsetMeters);
                    WritePaint(stroke, location);
                    break;
                default:
                    problems.Add(new RoadtexProblem(
                        $"{location}.type",
                        $"line type {stroke.type} is not available; select another type"));
                    break;
            }
            json.EndObject();
        }

        private void WritePaint(LineStyle stroke, string location)
        {
            json.Property("color", ToHexColor(stroke.color));
            json.Property("widthMeters", stroke.widthMeters);
            json.Property("paintThicknessFactor", stroke.paintHeightFactor);
            if (stroke.lineWeatheringOverride)
            {
                json.Name("weatheringOverride");
                json.BeginObject();
                json.Property("wear", stroke.wearOverrideValue);
                json.Property("fade", stroke.fadeOverrideValue);
                json.EndObject();
            }
            if (HasEffectiveWearMask(stroke))
            {
                WriteWearMask(stroke, location);
            }
        }

        private static bool HasEffectiveWearMask(LineStyle stroke)
        {
            return stroke.wearMask != null && stroke.wearMaskStrength > 0f;
        }

        private void WriteWearMask(LineStyle stroke, string location)
        {
            var imagePath = resolveImagePath(stroke.wearMask);
            if (string.IsNullOrEmpty(imagePath))
            {
                problems.Add(new RoadtexProblem(
                    $"{location}.wearMask.image.path",
                    $"wear mask texture \"{stroke.wearMask.name}\" is not saved as a file"));
                return;
            }

            json.Name("wearMask");
            json.BeginObject();
            json.Name("image");
            json.BeginObject();
            json.Property("path", imagePath);
            json.Property("channel", "luminance");
            json.Property("invert", false);
            json.EndObject();
            json.Property("strength", stroke.wearMaskStrength);
            json.Property(
                "lengthMeters",
                stroke.wearMaskTiling == WearMaskTiling.RepeatAlongV
                    ? stroke.wearMaskTileLengthMeters
                    : config.output.textureLengthMeters);
            json.EndObject();
        }

        private void WriteWeathering(WeatheringConfig weathering)
        {
            json.BeginObject();
            json.Property("lineWear", weathering.lineWear);
            json.Property("lineFade", weathering.lineFade);
            json.Property("lineEdgeFade", weathering.lineEdgeFade);
            json.Property("lineEdgeFadeWidthMillimeters", LineEdgeFadeWidthMillimeters);
            json.Property("tireTrackWear", weathering.tireTrackWear);
            json.Property("tireTrackMarkingWearStrength", weathering.tireTrackMarkingWearStrength);
            json.Name("tireTrack");
            WriteTireTrack(
                weathering.defaultTireTrackWidthMeters,
                weathering.defaultTireTrackSpacingMeters,
                weathering.defaultTireTrackColor,
                weathering.defaultTireTrackOpacity);
            json.Property("wetSurface", weathering.wetSurface);
            json.Property(
                "paintThicknessMillimeters",
                weathering.paintHeightStrength * PaintThicknessMillimetersPerStrength);
            json.EndObject();
        }

        private static string ToHexColor(Color color)
        {
            return "#" + ColorUtility.ToHtmlStringRGB(color);
        }
    }
}
