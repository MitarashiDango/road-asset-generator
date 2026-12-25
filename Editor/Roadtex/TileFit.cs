using System;
using System.Globalization;

namespace MitarashiDango.RoadAssetGenerator
{
    internal static class TileFit
    {
        // roadtex は、長さを整数回繰り返した合計とタイル長の差が 1 mm 以下であれば、タイル長を割り切るものとして扱う。
        // ウィンドウの警告を roadtex の警告と一致させるため、同じ基準で判定する。
        private const double ToleranceMeters = 0.001;
        private const double FloatingPointErrorMargin = 1e-9;

        public static bool Fits(float lengthMeters, float tileLengthMeters)
        {
            return Fits(AsRoadtexReads(lengthMeters), AsRoadtexReads(tileLengthMeters));
        }

        public static bool DashFits(float dashLengthMeters, float dashGapMeters, float tileLengthMeters)
        {
            return Fits(
                AsRoadtexReads(dashLengthMeters) + AsRoadtexReads(dashGapMeters),
                AsRoadtexReads(tileLengthMeters));
        }

        public static float NearestFittingLength(float lengthMeters, float tileLengthMeters)
        {
            var tileLength = AsRoadtexReads(tileLengthMeters);
            return (float)(tileLength / Repeats(AsRoadtexReads(lengthMeters), tileLength));
        }

        private static bool Fits(double lengthMeters, double tileLengthMeters)
        {
            var repeatedLength = Repeats(lengthMeters, tileLengthMeters) * lengthMeters;
            return Math.Abs(repeatedLength - tileLengthMeters) <= ToleranceMeters + FloatingPointErrorMargin;
        }

        private static double Repeats(double lengthMeters, double tileLengthMeters)
        {
            return Math.Max(1, Math.Round(tileLengthMeters / lengthMeters, MidpointRounding.AwayFromZero));
        }

        // roadtex は設定 JSON の 10 進表記を倍精度で読み取る。単精度の値をそのまま倍精度へ広げると、
        // 差が 1 mm ちょうどの長さで roadtex と判定が分かれるため、JSON に書く表記を経由して変換する。
        private static double AsRoadtexReads(float value)
        {
            return double.Parse(JsonWriter.Format(value), CultureInfo.InvariantCulture);
        }
    }
}
