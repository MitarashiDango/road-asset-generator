#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace MitarashiDango.RoadAssetGenerator
{
    /// <summary>
    /// roadtex が出力したテクスチャーにインポート設定を適用したうえで、
    /// それらを参照するマテリアルを新規作成または更新する。
    /// </summary>
    public static class RoadMaterialFactory
    {
        private enum TextureKind { Color, Normal, Linear }

        internal static void ImportTexturesAndCreateMaterial(RoadAssetPaths paths, OutputConfig output)
        {
            var longSidePixels = Mathf.Max((int)output.width, (int)output.height);
            ImportTexture(paths.Albedo, TextureKind.Color, longSidePixels);
            if (paths.Normal != null)
            {
                ImportTexture(paths.Normal, TextureKind.Normal, longSidePixels);
            }
            if (paths.MetallicSmoothness != null)
            {
                ImportTexture(paths.MetallicSmoothness, TextureKind.Linear, longSidePixels);
            }
            if (paths.AmbientOcclusion != null)
            {
                ImportTexture(paths.AmbientOcclusion, TextureKind.Linear, longSidePixels);
            }

            if (paths.Material != null)
            {
                CreateOrUpdateMaterial(paths, output.pipelineTarget);
            }
        }

        /// <summary>
        /// 現在アクティブなレンダーパイプラインを判定する。SRP が動作していない場合は
        /// Built-in を返す。
        /// </summary>
        public static PipelineTarget DetectPipeline()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null)
            {
                return PipelineTarget.BuiltIn;
            }
            var typeName = rp.GetType().FullName ?? string.Empty;
            if (typeName.Contains("Universal"))
            {
                return PipelineTarget.URP;
            }
            return PipelineTarget.BuiltIn;
        }

        private static void CreateOrUpdateMaterial(RoadAssetPaths paths, PipelineTarget pipeline)
        {
            if (pipeline == PipelineTarget.AutoDetect)
            {
                pipeline = DetectPipeline();
            }

            var shader = pipeline == PipelineTarget.URP
                ? Shader.Find("Universal Render Pipeline/Lit")
                : Shader.Find("Standard");

            if (shader == null)
            {
                Debug.LogWarning($"[RoadAssetGenerator] Shader for {pipeline} not found, falling back.");
                shader = Shader.Find("Standard") ?? Shader.Find("Universal Render Pipeline/Lit");
            }

            var mat = AssetDatabase.LoadAssetAtPath<Material>(paths.Material);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, paths.Material);
            }
            else
            {
                mat.shader = shader;
            }

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(paths.Albedo);
            var normal = paths.Normal == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(paths.Normal);
            var ms = paths.MetallicSmoothness == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(paths.MetallicSmoothness);
            var ao = paths.AmbientOcclusion == null ? null : AssetDatabase.LoadAssetAtPath<Texture2D>(paths.AmbientOcclusion);

            if (pipeline == PipelineTarget.URP)
            {
                ApplyUrpTextures(mat, albedo, normal, ms, ao);
            }
            else
            {
                ApplyBuiltInTextures(mat, albedo, normal, ms, ao);
            }

            mat.mainTextureScale = Vector2.one;
            EditorUtility.SetDirty(mat);
            AssetDatabase.SaveAssets();
        }

        private static void ApplyUrpTextures(Material mat, Texture2D albedo, Texture2D normal, Texture2D ms, Texture2D ao)
        {
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTexture("_MainTex", albedo); // 旧 URP 互換用。
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
                mat.SetFloat("_BumpScale", 1.0f);
            }
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.EnableKeyword("_METALLICSPECGLOSSMAP");
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Smoothness", 1f);
            }
            if (ao != null)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.EnableKeyword("_OCCLUSIONMAP");
                mat.SetFloat("_OcclusionStrength", 1f);
            }
            mat.SetFloat("_WorkflowMode", 1); // 1 = メタリックワークフロー。
        }

        private static void ApplyBuiltInTextures(Material mat, Texture2D albedo, Texture2D normal, Texture2D ms, Texture2D ao)
        {
            mat.SetTexture("_MainTex", albedo);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.EnableKeyword("_NORMALMAP");
            }
            if (ms != null)
            {
                mat.SetTexture("_MetallicGlossMap", ms);
                mat.EnableKeyword("_METALLICGLOSSMAP");
                mat.SetFloat("_Metallic", 0f);
                mat.SetFloat("_Glossiness", 1f);
                mat.SetFloat("_GlossMapScale", 1f);
                mat.SetInt("_SmoothnessTextureChannel", 0); // メタリックマップの A チャンネルからスムースネスを読む。
            }
            if (ao != null)
            {
                mat.SetTexture("_OcclusionMap", ao);
                mat.SetFloat("_OcclusionStrength", 1f);
            }
        }

        private static void ImportTexture(string path, TextureKind kind, int longSidePixels)
        {
            AssetDatabase.ImportAsset(path);
            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = kind == TextureKind.Normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            importer.sRGBTexture = (kind == TextureKind.Color);
            importer.alphaIsTransparency = false;
            importer.wrapModeU = TextureWrapMode.Clamp;
            importer.wrapModeV = TextureWrapMode.Repeat;
            importer.filterMode = FilterMode.Bilinear;
            importer.anisoLevel = 8;
            importer.mipmapEnabled = true;
            importer.maxTextureSize = Mathf.Max(importer.maxTextureSize, longSidePixels);
            importer.SaveAndReimport();
        }
    }
}
#endif
