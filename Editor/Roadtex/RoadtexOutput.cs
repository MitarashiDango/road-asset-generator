using System;
using System.Collections.Generic;

namespace MitarashiDango.RoadAssetGenerator
{
    [Serializable]
    internal sealed class RoadtexVersion
    {
        public string version;
        public int schemaVersion;
    }

    [Serializable]
    internal sealed class RoadtexResult
    {
        public RoadtexResultFiles files;
        public List<RoadtexWarning> warnings;
    }

    [Serializable]
    internal sealed class RoadtexResultFiles
    {
        public string albedo;
        public string normal;
        public string metallicSmoothness;
        public string ao;
    }

    [Serializable]
    internal sealed class RoadtexWarning
    {
        public string code;
        public string path;
        public string message;
    }
}
