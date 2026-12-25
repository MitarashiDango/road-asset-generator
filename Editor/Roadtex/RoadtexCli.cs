using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator
{
    internal sealed class RoadtexGenerateOutcome
    {
        private RoadtexGenerateOutcome(RoadtexResult result, IReadOnlyList<RoadtexProblem> problems)
        {
            Result = result;
            Problems = problems;
        }

        public RoadtexResult Result { get; }

        public IReadOnlyList<RoadtexProblem> Problems { get; }

        public bool Succeeded => Result != null;

        public static RoadtexGenerateOutcome Success(RoadtexResult result)
        {
            return new RoadtexGenerateOutcome(result, Array.Empty<RoadtexProblem>());
        }

        public static RoadtexGenerateOutcome Failure(IReadOnlyList<RoadtexProblem> problems)
        {
            return new RoadtexGenerateOutcome(null, problems);
        }
    }

    internal static class RoadtexCli
    {
        public static bool TryReadVersion(out RoadtexVersion version, out IReadOnlyList<RoadtexProblem> problems)
        {
            version = null;
            return RoadtexExecutable.TryLocate(out var executablePath, out problems)
                && TryReadVersion(executablePath, out version, out problems);
        }

        public static RoadtexGenerateOutcome Generate(RoadConfig config, RoadtexGenerateOptions options)
        {
            return Generate(config, options, AssetFilePath.FromTexture);
        }

        public static RoadtexGenerateOutcome Generate(
            RoadConfig config,
            RoadtexGenerateOptions options,
            Func<Texture2D, string> resolveImagePath)
        {
            if (!RoadtexConfigJson.TryWrite(config, resolveImagePath, out var configJson, out var problems)
                || !RoadtexExecutable.TryLocate(out var executablePath, out problems)
                || !TryReadVersion(executablePath, out var version, out problems))
            {
                return RoadtexGenerateOutcome.Failure(problems);
            }
            if (version.schemaVersion != RoadtexConfigJson.SchemaVersion)
            {
                return RoadtexGenerateOutcome.Failure(new[]
                {
                    new RoadtexProblem(
                        "schemaVersion",
                        $"roadtex {version.version} reads schema version {version.schemaVersion}, " +
                        $"but this package writes schema version {RoadtexConfigJson.SchemaVersion}"),
                });
            }

            var configPath = Path.GetTempFileName();
            try
            {
                File.WriteAllText(configPath, configJson, new UTF8Encoding(false));
                var output = RoadtexProcess.Run(executablePath, options.ToArguments(configPath));
                return output.ExitCode == 0
                    ? RoadtexGenerateOutcome.Success(JsonUtility.FromJson<RoadtexResult>(output.StandardOutput))
                    : RoadtexGenerateOutcome.Failure(RoadtexProblem.FromFailedRun(output.ExitCode, output.StandardError));
            }
            finally
            {
                File.Delete(configPath);
            }
        }

        private static bool TryReadVersion(
            string executablePath,
            out RoadtexVersion version,
            out IReadOnlyList<RoadtexProblem> problems)
        {
            var output = RoadtexProcess.Run(executablePath, new[] { "version" });
            if (output.ExitCode != 0)
            {
                version = null;
                problems = RoadtexProblem.FromFailedRun(output.ExitCode, output.StandardError);
                return false;
            }
            version = JsonUtility.FromJson<RoadtexVersion>(output.StandardOutput);
            problems = Array.Empty<RoadtexProblem>();
            return true;
        }
    }
}
