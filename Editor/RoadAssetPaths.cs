using System.Collections.Generic;

namespace MitarashiDango.RoadAssetGenerator
{
    internal sealed class RoadAssetPaths
    {
        private const string DefaultFolder = "Assets";
        private const string DefaultNamePrefix = "road";

        private RoadAssetPaths()
        {
        }

        public string Folder { get; private set; }

        public string NamePrefix { get; private set; }

        public string Albedo { get; private set; }

        public string Normal { get; private set; }

        public string MetallicSmoothness { get; private set; }

        public string AmbientOcclusion { get; private set; }

        public string Material { get; private set; }

        public IReadOnlyList<string> All
        {
            get
            {
                var paths = new List<string> { Albedo, Normal, MetallicSmoothness, AmbientOcclusion, Material };
                paths.RemoveAll(path => path == null);
                return paths;
            }
        }

        public static RoadAssetPaths FromOutputConfig(OutputConfig output)
        {
            var folder = string.IsNullOrEmpty(output.outputFolder) ? DefaultFolder : output.outputFolder;
            var namePrefix = string.IsNullOrEmpty(output.namePrefix) ? DefaultNamePrefix : output.namePrefix;
            var pathPrefix = $"{folder}/{namePrefix}_";
            return new RoadAssetPaths
            {
                Folder = folder,
                NamePrefix = namePrefix,
                Albedo = pathPrefix + "albedo.png",
                Normal = output.generateNormal ? pathPrefix + "normal.png" : null,
                MetallicSmoothness = output.generateMetallicSmoothness ? pathPrefix + "metallicSmoothness.png" : null,
                AmbientOcclusion = output.generateAO ? pathPrefix + "ao.png" : null,
                Material = output.generateMaterial ? pathPrefix + "material.mat" : null,
            };
        }
    }
}
