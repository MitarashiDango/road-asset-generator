using System.Collections.Generic;

namespace MitarashiDango.RoadAssetGenerator
{
    internal sealed class RoadtexGenerateOptions
    {
        public const string AlbedoMap = "albedo";
        public const string NormalMap = "normal";
        public const string MetallicSmoothnessMap = "metallic-smoothness";
        public const string AmbientOcclusionMap = "ao";

        public string OutputDirectory { get; set; }

        public string NamePrefix { get; set; }

        public int Width { get; set; }

        public int Height { get; set; }

        public IReadOnlyList<string> Maps { get; set; }

        public bool Overwrite { get; set; }

        public static RoadtexGenerateOptions FromOutputConfig(
            OutputConfig output, string outputDirectory, string namePrefix)
        {
            var maps = new List<string> { AlbedoMap };
            if (output.generateNormal)
            {
                maps.Add(NormalMap);
            }
            if (output.generateMetallicSmoothness)
            {
                maps.Add(MetallicSmoothnessMap);
            }
            if (output.generateAO)
            {
                maps.Add(AmbientOcclusionMap);
            }

            return new RoadtexGenerateOptions
            {
                OutputDirectory = outputDirectory,
                NamePrefix = namePrefix,
                Width = (int)output.width,
                Height = (int)output.height,
                Maps = maps,
            };
        }

        public IReadOnlyList<string> ToArguments(string configPath)
        {
            // 値を「--name value」の形式で渡すと、値が -h や --help の場合に roadtex は使い方の説明を出力して終了する。
            var arguments = new List<string>
            {
                "generate",
                $"--config={configPath}",
                $"--out-dir={OutputDirectory}",
                $"--name-prefix={NamePrefix}",
                $"--width={Width}",
                $"--height={Height}",
                $"--maps={string.Join(",", Maps)}",
            };
            if (Overwrite)
            {
                arguments.Add("--overwrite");
            }
            return arguments;
        }
    }
}
