using System.Collections.Generic;
using System.IO;
using UnityEditor;

namespace MitarashiDango.RoadAssetGenerator
{
    internal static class RoadAssetGeneration
    {
        public static IReadOnlyList<string> ExistingAssets(RoadAssetPaths paths)
        {
            var existing = new List<string>();
            foreach (var path in paths.All)
            {
                if (AssetDatabase.AssetPathToGUID(path, AssetPathToGUIDOptions.OnlyExistingAssets).Length > 0)
                {
                    existing.Add(path);
                }
            }
            return existing;
        }

        public static RoadtexGenerateOutcome Run(RoadConfig config, bool overwrite)
        {
            var paths = RoadAssetPaths.FromOutputConfig(config.output);
            EnsureFolder(paths.Folder);

            var options = RoadtexGenerateOptions.FromOutputConfig(
                config.output, AssetFilePath.FromAssetPath(paths.Folder), paths.NamePrefix);
            options.Overwrite = overwrite;

            var outcome = RoadtexCli.Generate(config, options);
            if (outcome.Succeeded)
            {
                RoadMaterialFactory.ImportTexturesAndCreateMaterial(paths, config.output);
            }
            return outcome;
        }

        private static void EnsureFolder(string assetPath)
        {
            if (AssetDatabase.IsValidFolder(assetPath))
            {
                return;
            }
            var parent = Path.GetDirectoryName(assetPath).Replace('\\', '/');
            var leaf = Path.GetFileName(assetPath);
            if (!AssetDatabase.IsValidFolder(parent))
            {
                EnsureFolder(parent);
            }
            if (AssetDatabase.CreateFolder(parent, leaf).Length == 0)
            {
                throw new IOException($"Could not create the folder {assetPath}");
            }
        }
    }
}
