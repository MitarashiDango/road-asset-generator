using System.IO;
using UnityEditor;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator
{
    internal static class AssetFilePath
    {
        public static string FromAssetPath(string assetPath)
        {
            return Path.GetFullPath(FileUtil.GetPhysicalPath(assetPath)).Replace('\\', '/');
        }

        public static string FromTexture(Texture2D texture)
        {
            var assetPath = AssetDatabase.GetAssetPath(texture);
            return string.IsNullOrEmpty(assetPath) ? null : FromAssetPath(assetPath);
        }
    }
}
