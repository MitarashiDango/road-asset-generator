using System;
using System.Collections.Generic;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator
{
    internal sealed class RoadtexConfigJson
    {
        public const int SchemaVersion = 1;

        private const float PaintThicknessMillimetersPerStrength = 3.5f;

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
            WriteSurface(config.surface);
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

        private void WriteSurface(SurfaceConfig surface)
        {
            json.BeginObject();
            if (surface.UsesImage)
            {
                json.Name("imageSizeMeters");
                json.BeginObject();
                json.Property("u", surface.imageSizeUMeters);
                json.Property("v", surface.imageSizeVMeters);
                json.EndObject();

                json.Name("seamBlend");
                json.BeginObject();
                json.Property("u", surface.seamBlendU);
                json.Property("v", surface.seamBlendV);
                json.Property("overlapRatio", surface.seamBlendOverlapRatio);
                json.EndObject();
            }

            json.Name("color");
            WriteSurfaceColor(surface);
            json.Name("height");
            WriteSurfaceHeight(surface);
            json.Name("smoothness");
            WriteSurfaceValue(surface.smoothnessSource, surface.smoothnessImage, "surface.smoothness");
            json.Name("ao");
            WriteSurfaceValue(surface.aoSource, surface.aoImage, "surface.ao");

            json.EndObject();
        }

        private void WriteSurfaceColor(SurfaceConfig surface)
        {
            json.BeginObject();
            switch (surface.colorSource)
            {
                case SurfaceColorSource.Procedural:
                    json.Property("source", "procedural");
                    json.Property("baseColor", ToHexColor(surface.baseColor));
                    json.Property("brightSpeckAmount", surface.brightSpeckAmount);
                    json.Property("darkSpeckAmount", surface.darkSpeckAmount);
                    break;
                case SurfaceColorSource.Image:
                    json.Property("source", "image");
                    json.Name("image");
                    json.BeginObject();
                    WriteImagePath(surface.colorImage, "surface.color.image.path");
                    json.EndObject();
                    json.Name("flatten");
                    json.BeginObject();
                    json.Property("strength", surface.flattenStrength);
                    json.Property("radiusRatio", surface.flattenRadiusRatio);
                    json.EndObject();
                    break;
            }
            json.EndObject();
        }

        private void WriteSurfaceHeight(SurfaceConfig surface)
        {
            json.BeginObject();
            switch (surface.heightSource)
            {
                case SurfaceHeightSource.Noise:
                    json.Property("source", "noise");
                    json.Property("style", surface.noiseStyle.ToString().ToLowerInvariant());
                    json.Property("intensity", surface.noiseIntensity);
                    break;
                case SurfaceHeightSource.Image:
                    json.Property("source", "image");
                    WriteChannelImage(surface.heightImage, "surface.height.image.path");
                    json.Property("rangeMillimeters", surface.heightRangeMillimeters);
                    break;
                case SurfaceHeightSource.Luminance:
                    json.Property("source", "luminance");
                    json.Property("rangeMillimeters", surface.heightRangeMillimeters);
                    json.Property("invert", surface.invertLuminanceHeight);
                    break;
                case SurfaceHeightSource.None:
                    json.Property("source", "none");
                    break;
            }
            json.EndObject();
        }

        private void WriteSurfaceValue(SurfaceValueSource source, ChannelImage image, string location)
        {
            json.BeginObject();
            switch (source)
            {
                case SurfaceValueSource.Procedural:
                    json.Property("source", "procedural");
                    break;
                case SurfaceValueSource.Image:
                    json.Property("source", "image");
                    WriteChannelImage(image, $"{location}.image.path");
                    break;
            }
            json.EndObject();
        }

        private void WriteChannelImage(ChannelImage image, string pathLocation)
        {
            json.Name("image");
            json.BeginObject();
            WriteImagePath(image.texture, pathLocation);
            json.Property("channel", image.channel.ToString().ToLowerInvariant());
            json.Property("invert", image.invert);
            json.EndObject();
        }

        private void WriteImagePath(Texture2D texture, string location)
        {
            if (texture == null)
            {
                problems.Add(new RoadtexProblem(location, "no image is selected"));
                return;
            }

            var imagePath = resolveImagePath(texture);
            if (string.IsNullOrEmpty(imagePath))
            {
                problems.Add(new RoadtexProblem(location, $"texture \"{texture.name}\" is not saved as a file"));
                return;
            }

            json.Property("path", imagePath);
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
            json.Name("wearMask");
            json.BeginObject();
            json.Name("image");
            json.BeginObject();
            WriteImagePath(stroke.wearMask, $"{location}.wearMask.image.path");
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
            json.Property("lineEdgeFadeWidthMillimeters", weathering.lineEdgeFadeWidthMillimeters);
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
