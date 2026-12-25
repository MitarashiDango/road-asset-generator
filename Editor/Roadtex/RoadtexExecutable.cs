using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor.Compilation;
using UnityEngine;

namespace MitarashiDango.RoadAssetGenerator
{
    internal static class RoadtexExecutable
    {
        private const string WindowsPathFromEditorDirectory = "Bin/win-x64/roadtex.exe";

        public static string WindowsPath()
        {
            var assemblyName = typeof(RoadtexExecutable).Assembly.GetName().Name;
            var assemblyDefinitionPath = AssetFilePath.FromAssetPath(
                CompilationPipeline.GetAssemblyDefinitionFilePathFromAssemblyName(assemblyName));
            return Path.GetDirectoryName(assemblyDefinitionPath).Replace('\\', '/')
                + "/" + WindowsPathFromEditorDirectory;
        }

        public static bool TryLocate(out string executablePath, out IReadOnlyList<RoadtexProblem> problems)
        {
            executablePath = null;
            if (Application.platform != RuntimePlatform.WindowsEditor)
            {
                problems = new[] { new RoadtexProblem(string.Empty, "roadtex is provided only for the Windows editor") };
                return false;
            }

            var windowsPath = WindowsPath();
            if (!File.Exists(windowsPath))
            {
                problems = new[] { new RoadtexProblem(string.Empty, $"roadtex was not found at {windowsPath}") };
                return false;
            }

            executablePath = windowsPath;
            problems = Array.Empty<RoadtexProblem>();
            return true;
        }
    }
}
