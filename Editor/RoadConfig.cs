using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;

namespace MitarashiDango.RoadAssetGenerator
{
    public enum LineType { None, Solid, Dashed }
    public enum NoiseStyle { Smooth, Standard, Aggregate, Coarse, Worn, Concrete }
    public enum SurfaceColorSource { Procedural, Image }
    public enum SurfaceHeightSource { Noise, Image, Luminance, None }
    public enum SurfaceValueSource { Procedural, Image }
    public enum ImageChannel { Luminance, R, G, B, A }
    public enum PipelineTarget { AutoDetect, BuiltIn, URP }
    public enum TextureResolution { _512 = 512, _1024 = 1024, _2048 = 2048, _4096 = 4096 }
    public enum WearMaskTiling { StretchAlongV, RepeatAlongV }

    /// <summary>1 本の線ストロークを描画するための見た目設定。</summary>
    [Serializable]
    public class LineStyle
    {
        public LineType type = LineType.Solid;
        public Color color = Color.white;
        [Min(0f)] public float widthMeters = 0.15f;

        // Dashed 専用パラメータ。
        [Min(0.05f)] public float dashLengthMeters = 5f;
        [Min(0.05f)] public float dashGapMeters = 5f;

        // V 軸方向の位相オフセット。テクスチャ上端 (V=0) からの距離。
        public float dashOffsetMeters = 2.5f;

        /// <summary>
        /// このストロークが高さマップ (およびそれを介して法線マップ) に与える塗装厚みの倍率。
        /// 0 = 平坦、1 = 標準、1 超 = より厚塗り。<see cref="WeatheringConfig.paintHeightStrength"/>
        /// と <see cref="WeatheringConfig.lineWear"/> で全体スケールが調整される。
        /// </summary>
        [Min(0f)] public float paintHeightFactor = 1.0f;

        // ---- ストローク単位の劣化上書き ----
        // OFF の場合は WeatheringConfig.lineWear / lineFade を使用する。
        public bool lineWeatheringOverride = false;
        [Range(0f, 1f)] public float wearOverrideValue = 0.15f;
        [Range(0f, 1f)] public float fadeOverrideValue = 0.08f;
        public Texture2D wearMask;
        [Range(0f, 1f)] public float wearMaskStrength = 1.0f;
        public WearMaskTiling wearMaskTiling = WearMaskTiling.StretchAlongV;
        [Min(0.1f)] public float wearMaskTileLengthMeters = 10f;

        public LineStyle Clone()
        {
            return new LineStyle
            {
                type = type,
                color = color,
                widthMeters = widthMeters,
                dashLengthMeters = dashLengthMeters,
                dashGapMeters = dashGapMeters,
                dashOffsetMeters = dashOffsetMeters,
                paintHeightFactor = paintHeightFactor,
                lineWeatheringOverride = lineWeatheringOverride,
                wearOverrideValue = wearOverrideValue,
                fadeOverrideValue = fadeOverrideValue,
                wearMask = wearMask,
                wearMaskStrength = wearMaskStrength,
                wearMaskTiling = wearMaskTiling,
                wearMaskTileLengthMeters = wearMaskTileLengthMeters,
            };
        }
    }

    /// <summary>
    /// レーン間 (またはレーンと路側帯の間) の境界線。任意本数のストロークを保持し、
    /// 隣接ストローク間の中心間隔 (spacingsMeters) を明示的に持つ。
    /// </summary>
    [Serializable]
    public class LineConfig
    {
        public string label = "Line";

        // この境界に描かれるストローク群。U 軸方向に左から右の物理順で並ぶ。
        public List<LineStyle> strokes = new List<LineStyle>();

        // 隣接ストローク間の中心間隔。要素数は strokes.Count - 1 となる。
        public List<float> spacingsMeters = new List<float>();

        public static LineConfig Single(string label, LineStyle s)
            => new LineConfig
            {
                label = label,
                strokes = new List<LineStyle> { s },
            };

        public static LineConfig Double(string label, LineStyle a, LineStyle b, float spacing)
            => new LineConfig
            {
                label = label,
                strokes = new List<LineStyle> { a, b },
                spacingsMeters = new List<float> { spacing },
            };

        /// <summary>
        /// この境界線が U 軸方向に占める範囲 (スロット) を計算する。配置軸は
        /// ストロークを置く位置。ストローク幅が左右対称なら
        /// <paramref name="leftHalf"/> と <paramref name="rightHalf"/> は等しい。
        /// </summary>
        /// <param name="leftHalf">スロット左端から配置軸までの距離。</param>
        /// <param name="rightHalf">配置軸からスロット右端までの距離。</param>
        /// <param name="slotWidth">スロットが U 軸方向に占める総幅。</param>
        public void ComputeSlotInfo(out float leftHalf, out float rightHalf, out float slotWidth)
        {
            leftHalf = 0f;
            rightHalf = 0f;
            slotWidth = 0f;
            if (strokes == null || strokes.Count == 0)
            {
                return;
            }

            var gapCount = Mathf.Min(strokes.Count - 1, spacingsMeters?.Count ?? 0);
            var totalSpacing = 0f;
            for (var i = 0; i < gapCount; i++)
            {
                totalSpacing += Mathf.Max(0f, spacingsMeters[i]);
            }

            var cursor = -totalSpacing * 0.5f;
            var minU = 0f;
            var maxU = 0f;
            var any = false;
            for (var i = 0; i < strokes.Count; i++)
            {
                var s = strokes[i];
                if (s != null && s.type != LineType.None && s.widthMeters > 0f)
                {
                    var halfW = s.widthMeters * 0.5f;
                    var l = cursor - halfW;
                    var r = cursor + halfW;
                    if (!any)
                    {
                        minU = l;
                        maxU = r;
                        any = true;
                    }
                    else
                    {
                        if (l < minU) { minU = l; }
                        if (r > maxU) { maxU = r; }
                    }
                }
                if (i < gapCount)
                {
                    cursor += Mathf.Max(0f, spacingsMeters[i]);
                }
            }
            if (any)
            {
                leftHalf = -minU;
                rightHalf = maxU;
                slotWidth = leftHalf + rightHalf;
            }
        }
    }

    /// <summary>1 つの走行レーン。</summary>
    [Serializable]
    public class LaneConfig
    {
        public string label = "Lane";
        [Min(0.5f)] public float widthMeters = 3.0f;

        // ---- レーン単位のタイヤ跡摩耗 ----
        // 全体設定 (Weathering.tireTrackWear) に加算されるレーン固有の追加摩耗。
        // 例: 全体 0.2 + レーン 0.3 → このレーンの実効摩耗強度は 0.5 (最大 1.0)。
        [Range(0f, 1f)] public float tireTrackWearBoost = 0f;
        public bool tireTrackOverride = false;
        [Min(0.05f)] public float tireTrackWidthMeters = 1.08f;
        [Min(0f)] public float tireTrackSpacingMeters = 1.70f;
        public Color tireTrackColor = new Color(0.05f, 0.05f, 0.06f);
        [Range(0f, 1f)] public float tireTrackOpacity = 0.30f;

        // ---- 路面色 (カーブ警戒の赤路面など) ----
        public bool surfaceTint = false;
        public Color surfaceTintColor = new Color(0.55f, 0.20f, 0.18f);
        [Range(0f, 1f)] public float surfaceTintStrength = 0.7f;
    }

    [Serializable]
    public class ShoulderConfig
    {
        [Min(0f)] public float widthMeters = 0.75f;
        // 加算的な明度オフセット(-0.5 〜 +0.5)。
        [Range(-0.5f, 0.5f)] public float colorTint = 0.04f;
    }

    [Serializable]
    public class ChannelImage
    {
        public Texture2D texture;
        public ImageChannel channel = ImageChannel.Luminance;
        public bool invert = false;
    }

    [Serializable]
    public class SurfaceConfig
    {
        public SurfaceColorSource colorSource = SurfaceColorSource.Procedural;
        public Color baseColor = new Color(74f / 255f, 72f / 255f, 68f / 255f);
        [Range(0f, 0.05f)] public float brightSpeckAmount = 0.015f;
        [Range(0f, 0.05f)] public float darkSpeckAmount = 0.008f;
        public Texture2D colorImage;
        [Range(0f, 1f)] public float flattenStrength = 0f;
        [Range(0.01f, 0.5f)] public float flattenRadiusRatio = 0.25f;

        public SurfaceHeightSource heightSource = SurfaceHeightSource.Noise;
        public NoiseStyle noiseStyle = NoiseStyle.Standard;
        [Range(0f, 2f)] public float noiseIntensity = 1f;
        public ChannelImage heightImage = new ChannelImage();
        [Min(0f)] public float heightRangeMillimeters = 2f;
        public bool invertLuminanceHeight = false;

        public SurfaceValueSource smoothnessSource = SurfaceValueSource.Procedural;
        public ChannelImage smoothnessImage = new ChannelImage();

        public SurfaceValueSource aoSource = SurfaceValueSource.Procedural;
        public ChannelImage aoImage = new ChannelImage();

        // 継ぎ目を取り除いた後の画像 1 枚が路面上で占める実寸。全チャンネルの画像で共有する。
        [Min(0.01f)] public float imageSizeUMeters = 2f;
        [Min(0.01f)] public float imageSizeVMeters = 2f;
        public bool seamBlendU = true;
        public bool seamBlendV = true;
        [Range(0.01f, 0.5f)] public float seamBlendOverlapRatio = 0.15f;

        public bool UsesImage =>
            colorSource == SurfaceColorSource.Image
            || heightSource == SurfaceHeightSource.Image
            || smoothnessSource == SurfaceValueSource.Image
            || aoSource == SurfaceValueSource.Image;
    }

    [Serializable]
    public class WeatheringConfig
    {
        // 線の縁の摩耗。塗装高さの寄与も同時に減衰させる。
        [Range(0f, 1f)] public float lineWear = 0.15f;
        [Range(0f, 1f)] public float lineFade = 0.08f;
        // 路面標示の U/V 端を下地色になじませる強度。0 = 端までシャープ。
        [Range(0f, 1f)] public float lineEdgeFade = 0.08f;
        [Min(0f)] public float lineEdgeFadeWidthMillimeters = 8f;
        // タイヤ跡によるレーン中央付近の劣化強度。レーンごとの追加調整は LaneConfig.tireTrackWearBoost で行う。
        [Range(0f, 1f)] public float tireTrackWear = 0.0f;
        // タイヤ跡が境界線に与える摩耗の強度。
        // 0 = 境界線はタイヤ跡の影響を受けない、1 = タイヤ跡上で境界線が完全に下地色へ近づく。
        [Range(0f, 1f)] public float tireTrackMarkingWearStrength = 0.5f;
        [Min(0.05f)] public float defaultTireTrackWidthMeters = 1.08f;
        [Min(0f)] public float defaultTireTrackSpacingMeters = 1.70f;
        public Color defaultTireTrackColor = new Color(0.05f, 0.05f, 0.06f);
        [Range(0f, 1f)] public float defaultTireTrackOpacity = 0.30f;
        public bool wetSurface = false;
        // 法線マップへの塗装高さ寄与の全体倍率。0 = 塗装の凸なし。
        [Range(0f, 3f)] public float paintHeightStrength = 1.0f;
    }

    [Serializable]
    public class OutputConfig : ISerializationCallbackReceiver
    {
        public TextureResolution width = TextureResolution._1024;
        public TextureResolution height = TextureResolution._1024;
        // 幅と高さを分ける前に保存したアセットは、正方形の一辺を resolution に持つ。
        [SerializeField, HideInInspector] private int resolution;
        // V 軸方向(進行方向)に 1 タイルがカバーするメートル数。
        [Min(1f)] public float textureLengthMeters = 10f;
        public string outputFolder = "Assets/RoadTextures";
        public string namePrefix = "road";
        public bool generateNormal = true;
        public bool generateMetallicSmoothness = true;
        public bool generateAO = true;
        public bool generateMaterial = true;
        public PipelineTarget pipelineTarget = PipelineTarget.AutoDetect;
        public int seed = 42;

        void ISerializationCallbackReceiver.OnBeforeSerialize()
        {
        }

        void ISerializationCallbackReceiver.OnAfterDeserialize()
        {
            if (resolution == 0)
            {
                return;
            }
            width = (TextureResolution)resolution;
            height = (TextureResolution)resolution;
            resolution = 0;
        }
    }

    /// <summary>
    /// 道路定義のトップレベルクラス。道路全体の幅は (路側帯幅 + 各レーン幅 + 各境界線スロット幅) の総和となり、
    /// 境界線の太さや本数に関係なく、各レーンは生成テクスチャ上で正確にその走行可能幅を占める。
    /// </summary>
    [Serializable]
    public class RoadConfig
    {
        public ShoulderConfig leftShoulder = new ShoulderConfig();
        public ShoulderConfig rightShoulder = new ShoulderConfig();
        public List<LaneConfig> lanes = new List<LaneConfig>();
        // 境界線。lines.Count == lanes.Count + 1 を維持する必要がある。
        // lines[0] = 左外側線、lines[N] = 右外側線、lines[i] = lane[i-1] と lane[i] の間。
        public List<LineConfig> lines = new List<LineConfig>();
        [FormerlySerializedAs("asphalt")] public SurfaceConfig surface = new SurfaceConfig();
        public WeatheringConfig weathering = new WeatheringConfig();
        public OutputConfig output = new OutputConfig();

        public float TotalWidthMeters
        {
            get
            {
                var w = leftShoulder.widthMeters + rightShoulder.widthMeters;
                foreach (var lane in lanes)
                {
                    w += lane.widthMeters;
                }
                if (lines != null)
                {
                    foreach (var line in lines)
                    {
                        if (line == null)
                        {
                            continue;
                        }
                        line.ComputeSlotInfo(out _, out _, out var slot);
                        w += slot;
                    }
                }
                return w;
            }
        }

        /// <summary><c>lines.Count == lanes.Count + 1</c> を保つ。不足分は既定値で補完する。</summary>
        public void EnsureLineCount()
        {
            var desired = lanes.Count + 1;
            while (lines.Count < desired)
            {
                lines.Add(MakeDefaultBoundaryLine(lines.Count));
            }
            while (lines.Count > desired)
            {
                lines.RemoveAt(lines.Count - 1);
            }
        }

        private LineConfig MakeDefaultBoundaryLine(int index)
        {
            var total = lanes.Count + 1;
            var isOuter = index == 0 || index == total - 1;
            return LineConfig.Single(
                isOuter ? "Outer Edge" : "Lane Divider",
                MakeWhiteLine(isOuter ? LineType.Solid : LineType.Dashed));
        }

        // ---------------------------------------------------------------------------------
        // 組み込みプリセット(日本仕様の代表的な構成)
        // ---------------------------------------------------------------------------------

        public static RoadConfig PresetMountainRoad_NoOvertaking()
        {
            // 山道・追越し禁止：片側1車線、中央 黄実線
            var c = NewTwoLaneRoad(shoulder: 0.75f);
            c.lines = new List<LineConfig>
            {
                LineConfig.Single("Left Edge",  MakeWhiteLine(LineType.Solid)),
                LineConfig.Single("Center (Yellow Solid)", MakeYellowLine(LineType.Solid)),
                LineConfig.Single("Right Edge", MakeWhiteLine(LineType.Solid)),
            };
            return c;
        }

        public static RoadConfig PresetMountainRoad_PassingOK()
        {
            // 山道・追越し可：片側1車線、中央 白破線
            var c = NewTwoLaneRoad(shoulder: 0.75f);
            c.lines = new List<LineConfig>
            {
                LineConfig.Single("Left Edge",  MakeWhiteLine(LineType.Solid)),
                LineConfig.Single("Center (White Dashed)", MakeWhiteLine(LineType.Dashed)),
                LineConfig.Single("Right Edge", MakeWhiteLine(LineType.Solid)),
            };
            return c;
        }

        public static RoadConfig PresetFourLane()
        {
            // 4 車線・中央二重黄実線、車線間白破線。
            var c = new RoadConfig();
            c.leftShoulder.widthMeters = 1.0f;
            c.rightShoulder.widthMeters = 1.0f;
            for (var i = 0; i < 4; i++)
            {
                c.lanes.Add(new LaneConfig
                {
                    label = $"Lane {i + 1}",
                    widthMeters = 3.25f,
                });
            }
            c.lines = new List<LineConfig>
            {
                LineConfig.Single("Left Edge",   MakeWhiteLine(LineType.Solid)),
                LineConfig.Single("Lane Divider", MakeWhiteLine(LineType.Dashed)),
                LineConfig.Double("Center (Double Yellow)",
                    MakeYellowLine(LineType.Solid),
                    MakeYellowLine(LineType.Solid),
                    spacing: 0.30f),
                LineConfig.Single("Lane Divider", MakeWhiteLine(LineType.Dashed)),
                LineConfig.Single("Right Edge",  MakeWhiteLine(LineType.Solid)),
            };
            return c;
        }

        public static RoadConfig PresetNarrowLane15()
        {
            // 1.5車線山道：中央線なし、外側線のみ
            var c = NewSingleLaneRoad(shoulder: 0.25f, laneWidth: 4.0f, laneLabel: "Single Lane");
            c.lines = new List<LineConfig>
            {
                LineConfig.Single("Left Edge",  MakeWhiteLine(LineType.Solid)),
                LineConfig.Single("Right Edge", MakeWhiteLine(LineType.Solid)),
            };
            return c;
        }

        public static RoadConfig PresetSingleLane()
        {
            // 1車線道路：細めの一方通行路。両側に白実線(路側帯線)。
            var c = NewSingleLaneRoad(shoulder: 0.5f, laneWidth: 3.0f, laneLabel: "Lane");
            c.lines = new List<LineConfig>
            {
                LineConfig.Single("Left Edge",  MakeWhiteLine(LineType.Solid)),
                LineConfig.Single("Right Edge", MakeWhiteLine(LineType.Solid)),
            };
            return c;
        }

        public static RoadConfig PresetNoLaneMarkings()
        {
            // 車線なし道路：区画線なし (住宅地の生活道路や農道など)。走行領域のみ。
            var c = NewSingleLaneRoad(shoulder: 0.25f, laneWidth: 4.0f, laneLabel: "Lane");
            c.lines = new List<LineConfig>
            {
                LineConfig.Single("Left Edge",  MakeWhiteLine(LineType.None)),
                LineConfig.Single("Right Edge", MakeWhiteLine(LineType.None)),
            };
            return c;
        }

        // ---------------------------------------------------------------------------------
        // プリセット構築用ヘルパー
        // ---------------------------------------------------------------------------------

        private static readonly Color YellowLineColor = new Color(232f / 255f, 168f / 255f, 32f / 255f);

        private static RoadConfig NewSingleLaneRoad(float shoulder, float laneWidth, string laneLabel)
        {
            var c = new RoadConfig();
            c.leftShoulder.widthMeters = shoulder;
            c.rightShoulder.widthMeters = shoulder;
            c.lanes.Add(new LaneConfig
            {
                label = laneLabel,
                widthMeters = laneWidth,
            });
            return c;
        }

        private static RoadConfig NewTwoLaneRoad(float shoulder)
        {
            var c = new RoadConfig();
            c.leftShoulder.widthMeters = shoulder;
            c.rightShoulder.widthMeters = shoulder;
            c.lanes.Add(new LaneConfig { label = "Lane (forward)",  widthMeters = 3.0f });
            c.lanes.Add(new LaneConfig { label = "Lane (oncoming)", widthMeters = 3.0f });
            return c;
        }

        private static LineStyle MakeWhiteLine(LineType type)
        {
            return new LineStyle
            {
                type = type,
                color = Color.white,
                widthMeters = 0.15f,
                dashLengthMeters = 5f,
                dashGapMeters = 5f,
                dashOffsetMeters = 2.5f,
            };
        }

        private static LineStyle MakeYellowLine(LineType type)
        {
            return new LineStyle
            {
                type = type,
                color = YellowLineColor,
                widthMeters = 0.15f,
            };
        }
    }
}
