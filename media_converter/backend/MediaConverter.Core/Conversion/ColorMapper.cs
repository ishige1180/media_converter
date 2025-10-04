using MediaConverter.Core.Models;

namespace MediaConverter.Core.Conversion
{
    /// <summary>
    /// 色変換エンジン
    /// 最終設計仕様書に基づく音↔色の科学的マッピング
    /// </summary>
    public class ColorMapper
    {
        /// <summary>
        /// 音響特徴量を色データに変換
        /// 音の大きさ→彩度、音程→明度、音色→色相
        /// </summary>
        /// <param name="features">音響特徴量配列</param>
        /// <returns>色データ配列</returns>
        public ColorData[] ConvertAudioToColor(AudioFeatures[] features)
        {
            return features.Select((f, index) => new ColorData
            {
                Hue = ConvertTimbreToHue(f.Timbre),        // 音色 → 色相 (0-360°)
                Saturation = ConvertVolumeToSaturation(f.Volume), // 音の大きさ → 彩度 (0-100%)
                Value = ConvertPitchToBrightness(f.Pitch), // 音程 → 明度 (0-100%)
                X = index % 500, // 仮の座標（後で画像サイズに合わせて調整）
                Y = index / 500
            }).ToArray();
        }

        /// <summary>
        /// 色データを音響特徴量に逆変換
        /// 彩度→音の大きさ、明度→音程、色相→音色
        /// </summary>
        /// <param name="colors">色データ配列</param>
        /// <returns>音響特徴量配列</returns>
        public AudioFeatures[] ConvertColorToAudio(ColorData[] colors)
        {
            return ConvertColorToAudio(colors, 10.0); // デフォルト10秒
        }

        /// <summary>
        /// 色データを音響特徴量に逆変換（継続時間指定版）
        /// 彩度→音の大きさ、明度→音程、色相→音色
        /// </summary>
        /// <param name="colors">色データ配列</param>
        /// <param name="totalDurationSeconds">総継続時間（秒）</param>
        /// <returns>音響特徴量配列</returns>
        public AudioFeatures[] ConvertColorToAudio(ColorData[] colors, double totalDurationSeconds)
        {
            if (colors.Length == 0) return Array.Empty<AudioFeatures>();
            
            var segmentDuration = totalDurationSeconds / colors.Length;
            
            return colors.Select((c, index) => new AudioFeatures
            {
                Volume = ConvertSaturationToVolume(c.Saturation),     // 彩度 → 音の大きさ
                Pitch = ConvertBrightnessToPitch(c.Value),            // 明度 → 音程
                Timbre = ConvertHueToTimbre(c.Hue),                   // 色相 → 音色
                StartTime = index * segmentDuration,
                EndTime = (index + 1) * segmentDuration
            }).ToArray();
        }

        #region 音 → 色 変換メソッド

        /// <summary>
        /// 音色（MFCC複雑度 0-100）を色相（0-360°）に変換
        /// H = (MFCC_score / 100) × 360
        /// </summary>
        public double ConvertTimbreToHue(double timbreScore)
        {
            return Math.Max(0.0, Math.Min(360.0, (timbreScore / 100.0) * 360.0));
        }

        /// <summary>
        /// 音の大きさ（0-100）を彩度（0-100%）に変換
        /// S = Volume （直接マッピング）
        /// 音が大きいほど印象が強い → 彩度が高いほど鮮やか
        /// </summary>
        public double ConvertVolumeToSaturation(double volumeScore)
        {
            return Math.Max(0.0, Math.Min(100.0, volumeScore));
        }

        /// <summary>
        /// 音程（0-100）を明度（0-100%）に変換
        /// V = Pitch （直接マッピング）
        /// 音が高いほど明るい印象 → 明度が高いほど明るい
        /// </summary>
        public double ConvertPitchToBrightness(double pitchScore)
        {
            return Math.Max(0.0, Math.Min(100.0, pitchScore));
        }

        #endregion

        #region 色 → 音 逆変換メソッド

        /// <summary>
        /// 彩度（0-100%）を音の大きさ（0-100）に変換
        /// Volume = Saturation （直接マッピング）
        /// </summary>
        public double ConvertSaturationToVolume(double saturation)
        {
            return Math.Max(0.0, Math.Min(100.0, saturation));
        }

        /// <summary>
        /// 明度（0-100%）を音程（0-100）に変換
        /// Pitch = Value （直接マッピング）
        /// </summary>
        public double ConvertBrightnessToPitch(double brightness)
        {
            return Math.Max(0.0, Math.Min(100.0, brightness));
        }

        /// <summary>
        /// 色相（0-360°）を音色（0-100）に変換
        /// Timbre = (H / 360) × 100
        /// </summary>
        public double ConvertHueToTimbre(double hue)
        {
            return Math.Max(0.0, Math.Min(100.0, (hue / 360.0) * 100.0));
        }

        #endregion

        #region ユーティリティメソッド

        /// <summary>
        /// HSVからRGBに変換（ImageSharpでも使用可能）
        /// </summary>
        /// <param name="hue">色相 (0-360)</param>
        /// <param name="saturation">彩度 (0-100)</param>
        /// <param name="value">明度 (0-100)</param>
        /// <returns>RGB値のタプル</returns>
        public (byte R, byte G, byte B) ConvertHsvToRgb(double hue, double saturation, double value)
        {
            // HSV値を0-1の範囲に正規化
            var h = hue / 360.0;
            var s = saturation / 100.0;
            var v = value / 100.0;

            var c = v * s;
            var x = c * (1 - Math.Abs((h * 6) % 2 - 1));
            var m = v - c;

            double r = 0, g = 0, b = 0;

            if (h >= 0 && h < 1.0 / 6.0)      { r = c; g = x; b = 0; }
            else if (h >= 1.0 / 6.0 && h < 2.0 / 6.0) { r = x; g = c; b = 0; }
            else if (h >= 2.0 / 6.0 && h < 3.0 / 6.0) { r = 0; g = c; b = x; }
            else if (h >= 3.0 / 6.0 && h < 4.0 / 6.0) { r = 0; g = x; b = c; }
            else if (h >= 4.0 / 6.0 && h < 5.0 / 6.0) { r = x; g = 0; b = c; }
            else if (h >= 5.0 / 6.0 && h < 1.0)       { r = c; g = 0; b = x; }

            return (
                (byte)Math.Round((r + m) * 255),
                (byte)Math.Round((g + m) * 255),
                (byte)Math.Round((b + m) * 255)
            );
        }

        /// <summary>
        /// RGBからHSVに変換
        /// </summary>
        /// <param name="r">赤成分 (0-255)</param>
        /// <param name="g">緑成分 (0-255)</param>
        /// <param name="b">青成分 (0-255)</param>
        /// <returns>HSV値のタプル</returns>
        public (double H, double S, double V) ConvertRgbToHsv(byte r, byte g, byte b)
        {
            var rNorm = r / 255.0;
            var gNorm = g / 255.0;
            var bNorm = b / 255.0;

            var max = Math.Max(rNorm, Math.Max(gNorm, bNorm));
            var min = Math.Min(rNorm, Math.Min(gNorm, bNorm));
            var delta = max - min;

            // 明度（Value）
            var v = max;

            // 彩度（Saturation）
            var s = max == 0 ? 0 : delta / max;

            // 色相（Hue）
            var h = 0.0;
            if (delta != 0)
            {
                if (max == rNorm)
                    h = ((gNorm - bNorm) / delta) % 6;
                else if (max == gNorm)
                    h = (bNorm - rNorm) / delta + 2;
                else if (max == bNorm)
                    h = (rNorm - gNorm) / delta + 4;
            }

            h *= 60;
            if (h < 0) h += 360;

            return (h, s * 100, v * 100);
        }

        #endregion
    }
}