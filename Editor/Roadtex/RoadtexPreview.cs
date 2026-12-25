using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator
{
    internal static class RoadtexPreview
    {
        private const int LongSidePixels = 512;
        private const string NamePrefix = "preview";

        // プレビューは出力より小さいため、画素数で判定される警告は出力サイズでの判定と一致しない。
        private static readonly string[] WarningCodesJudgedInPixels = { "stroke-too-thin", "stroke-gap-too-thin" };

        public static RoadtexGenerateOutcome RenderAlbedo(RoadConfig config, out Texture2D albedo)
        {
            albedo = null;
            var directory = Path.GetFullPath(FileUtil.GetUniqueTempPathInProject());
            try
            {
                var outcome = RoadtexCli.Generate(config, OptionsFor(config.output, directory));
                if (outcome.Succeeded)
                {
                    albedo = new Texture2D(2, 2, TextureFormat.RGB24, false);
                    albedo.LoadImage(File.ReadAllBytes(outcome.Result.files.albedo));
                    outcome.Result.warnings.RemoveAll(
                        warning => Array.IndexOf(WarningCodesJudgedInPixels, warning.code) >= 0);
                }
                return outcome;
            }
            finally
            {
                FileUtil.DeleteFileOrDirectory(directory);
            }
        }

        public static int PixelsFor(TextureResolution side, TextureResolution otherSide)
        {
            return LongSidePixels * (int)side / Math.Max((int)side, (int)otherSide);
        }

        private static RoadtexGenerateOptions OptionsFor(OutputConfig output, string directory)
        {
            return new RoadtexGenerateOptions
            {
                OutputDirectory = directory,
                NamePrefix = NamePrefix,
                Width = PixelsFor(output.width, output.height),
                Height = PixelsFor(output.height, output.width),
                Maps = new[] { RoadtexGenerateOptions.AlbedoMap },
            };
        }
    }
}
