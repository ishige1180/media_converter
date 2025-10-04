using MediaConverter.Core.Models;
using System.Text.Json;

namespace MediaConverter.Core.Conversion
{
    /// <summary>
    /// 可逆変換対応の色変換エンジン
    /// 変換時にメタデータを保存し、逆変換で完全復元を可能にする
    /// </summary>
    public class ReversibleColorMapper
    {
        /// <summary>
        /// 変換メタデータ
        /// </summary>
        public class ConversionMetadata
        {
            public string OriginalType { get; set; } = string.Empty; // "audio" or "image"
            public int OriginalWidth { get; set; }
            public int OriginalHeight { get; set; }
            public double OriginalDuration { get; set; }
            public int OriginalSampleRate { get; set; }
            public int OriginalSegmentCount { get; set; }
            public DateTime ConversionTimestamp { get; set; }
            public string ConversionId { get; set; } = string.Empty;
        }

        /// <summary>
        /// 音響特徴量を色データに変換（メタデータ付き）
        /// </summary>
        public (ColorData[] Colors, ConversionMetadata Metadata) ConvertAudioToColorWithMetadata(
            AudioFeatures[] features, 
            double originalDuration, 
            int originalSampleRate,
            string conversionId)
        {
            var colors = features.Select((f, index) => new ColorData
            {
                Hue = ConvertTimbreToHue(f.Timbre),
                Saturation = ConvertVolumeToSaturation(f.Volume),
                Value = ConvertPitchToBrightness(f.Pitch),
                X = index % 500, // 仮の座標
                Y = index / 500
            }).ToArray();

            var metadata = new ConversionMetadata
            {
                OriginalType = "audio",
                OriginalDuration = originalDuration,
                OriginalSampleRate = originalSampleRate,
                OriginalSegmentCount = features.Length,
                ConversionTimestamp = DateTime.UtcNow,
                ConversionId = conversionId
            };

            return (colors, metadata);
        }

        /// <summary>
        /// 色データを音響特徴量に変換（メタデータ使用）
        /// </summary>
        public AudioFeatures[] ConvertColorToAudioWithMetadata(
            ColorData[] colors, 
            ConversionMetadata? metadata = null)
        {
            // メタデータがある場合は元の分割数を使用
            var targetSegmentCount = metadata?.OriginalSegmentCount ?? colors.Length;
            var originalDuration = metadata?.OriginalDuration ?? 10.0;

            // 色データを元のセグメント数に合わせてサンプリング
            var resampledColors = ResampleColorData(colors, targetSegmentCount);
            
            var audioFeatures = new AudioFeatures[targetSegmentCount];
            var segmentDuration = originalDuration / targetSegmentCount;

            for (int i = 0; i < targetSegmentCount; i++)
            {
                var color = resampledColors[i];
                
                audioFeatures[i] = new AudioFeatures
                {
                    Volume = ConvertSaturationToVolume(color.Saturation),
                    Pitch = ConvertBrightnessToPitch(color.Value),  
                    Timbre = ConvertHueToTimbre(color.Hue),
                    StartTime = i * segmentDuration,
                    EndTime = (i + 1) * segmentDuration
                };
            }

            return audioFeatures;
        }

        /// <summary>
        /// 画像から色データを抽出（メタデータ付き）
        /// </summary>
        public (ColorData[] Colors, ConversionMetadata Metadata) ExtractColorsWithMetadata(
            ColorData[] originalColors,
            int width,
            int height, 
            string conversionId)
        {
            var metadata = new ConversionMetadata
            {
                OriginalType = "image",
                OriginalWidth = width,
                OriginalHeight = height,
                OriginalSegmentCount = originalColors.Length,
                ConversionTimestamp = DateTime.UtcNow,
                ConversionId = conversionId
            };

            return (originalColors, metadata);
        }

        /// <summary>
        /// 色データから元画像サイズで画像を再構成
        /// </summary>
        public ColorData[] ReconstructImageWithMetadata(
            ColorData[] colors, 
            ConversionMetadata? metadata = null)
        {
            if (metadata?.OriginalType != "image")
                return colors;

            var targetWidth = metadata.OriginalWidth;
            var targetHeight = metadata.OriginalHeight;
            var targetPixelCount = targetWidth * targetHeight;

            // 元の画像サイズに合わせてリサンプリング
            var reconstructedColors = new ColorData[targetPixelCount];
            
            for (int i = 0; i < targetPixelCount; i++)
            {
                // 元の色データからの補間
                var sourceIndex = (int)((long)i * colors.Length / targetPixelCount);
                sourceIndex = Math.Min(sourceIndex, colors.Length - 1);
                
                reconstructedColors[i] = new ColorData
                {
                    Hue = colors[sourceIndex].Hue,
                    Saturation = colors[sourceIndex].Saturation,
                    Value = colors[sourceIndex].Value,
                    X = i % targetWidth,
                    Y = i / targetWidth
                };
            }

            return reconstructedColors;
        }

        /// <summary>
        /// 色データのリサンプリング（品質保持）
        /// </summary>
        private ColorData[] ResampleColorData(ColorData[] source, int targetCount)
        {
            if (source.Length == targetCount)
                return source;

            var result = new ColorData[targetCount];

            for (int i = 0; i < targetCount; i++)
            {
                // 高精度補間
                var sourcePosition = (double)i * source.Length / targetCount;
                var sourceIndex = (int)Math.Floor(sourcePosition);
                var fraction = sourcePosition - sourceIndex;

                if (sourceIndex >= source.Length - 1)
                {
                    result[i] = source[source.Length - 1];
                }
                else
                {
                    // 線形補間
                    var color1 = source[sourceIndex];
                    var color2 = source[sourceIndex + 1];
                    
                    result[i] = new ColorData
                    {
                        Hue = InterpolateHue(color1.Hue, color2.Hue, fraction),
                        Saturation = Lerp(color1.Saturation, color2.Saturation, fraction),
                        Value = Lerp(color1.Value, color2.Value, fraction),
                        X = i % 500,
                        Y = i / 500
                    };
                }
            }

            return result;
        }

        /// <summary>
        /// 色相の補間（循環値考慮）
        /// </summary>
        private double InterpolateHue(double hue1, double hue2, double fraction)
        {
            var diff = hue2 - hue1;
            
            // 色相は360度で循環するため、短い方の経路を選択
            if (diff > 180)
                diff -= 360;
            else if (diff < -180)
                diff += 360;

            var result = hue1 + diff * fraction;
            
            // 0-360度の範囲に正規化
            if (result < 0) result += 360;
            if (result >= 360) result -= 360;
            
            return result;
        }

        /// <summary>
        /// 線形補間
        /// </summary>
        private double Lerp(double a, double b, double t)
        {
            return a + (b - a) * t;
        }

        /// <summary>
        /// メタデータをJSON文字列に変換
        /// </summary>
        public string SerializeMetadata(ConversionMetadata metadata)
        {
            return JsonSerializer.Serialize(metadata, new JsonSerializerOptions 
            { 
                WriteIndented = true 
            });
        }

        /// <summary>
        /// JSON文字列からメタデータを復元
        /// </summary>
        public ConversionMetadata? DeserializeMetadata(string json)
        {
            try
            {
                return JsonSerializer.Deserialize<ConversionMetadata>(json);
            }
            catch
            {
                return null;
            }
        }

        #region 基本変換メソッド（既存と同じ）

        private double ConvertTimbreToHue(double timbreScore)
        {
            return Math.Max(0.0, Math.Min(360.0, (timbreScore / 100.0) * 360.0));
        }

        private double ConvertVolumeToSaturation(double volumeScore)
        {
            return Math.Max(0.0, Math.Min(100.0, volumeScore));
        }

        private double ConvertPitchToBrightness(double pitchScore)
        {
            return Math.Max(0.0, Math.Min(100.0, pitchScore));
        }

        private double ConvertSaturationToVolume(double saturation)
        {
            return Math.Max(0.0, Math.Min(100.0, saturation));
        }

        private double ConvertBrightnessToPitch(double brightness)
        {
            return Math.Max(0.0, Math.Min(100.0, brightness));
        }

        private double ConvertHueToTimbre(double hue)
        {
            return Math.Max(0.0, Math.Min(100.0, (hue / 360.0) * 100.0));
        }

        #endregion
    }
}