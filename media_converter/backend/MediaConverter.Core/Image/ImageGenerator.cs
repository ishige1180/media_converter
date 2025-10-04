using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using SixLabors.ImageSharp.Processing;
using MediaConverter.Core.Models;
using MediaConverter.Core.Conversion;

namespace MediaConverter.Core.Image
{
    /// <summary>
    /// 画像生成エンジン
    /// ColorDataから画像を生成し、ImageSharpを使用してファイル出力
    /// </summary>
    public class ImageGenerator
    {
        private readonly ColorMapper _colorMapper;

        public ImageGenerator()
        {
            _colorMapper = new ColorMapper();
        }

        /// <summary>
        /// 色データ配列から指定サイズの画像を生成
        /// 左上から右下に向けて順次ピクセルを配置
        /// </summary>
        /// <param name="colorData">色データ配列</param>
        /// <param name="width">画像幅</param>
        /// <param name="height">画像高</param>
        /// <returns>生成された画像</returns>
        public Task<SixLabors.ImageSharp.Image<Rgb24>> GenerateImage(ColorData[] colorData, int width, int height)
        {
            try
            {
                var image = new SixLabors.ImageSharp.Image<Rgb24>(width, height);
                var totalPixels = width * height;

                // 色データを画像サイズに合わせてサンプリング
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        var pixelIndex = y * width + x;
                        
                        // 25,000色データから対応する色を取得
                        var colorIndex = (int)((long)pixelIndex * colorData.Length / totalPixels);
                        colorIndex = Math.Min(colorIndex, colorData.Length - 1);
                        
                        var color = colorData[colorIndex];
                        
                        // HSVからRGBに変換
                        var rgb = _colorMapper.ConvertHsvToRgb(color.Hue, color.Saturation, color.Value);
                        
                        // ピクセルを設定
                        image[x, y] = new Rgb24(rgb.R, rgb.G, rgb.B);
                    }
                }

                return Task.FromResult(image);
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"画像生成中にエラーが発生しました: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 画像ファイルを読み込んで色データ配列を抽出
        /// 画像→音声変換時に使用
        /// </summary>
        /// <param name="imagePath">画像ファイルパス</param>
        /// <returns>色データ配列</returns>
        public async Task<ColorData[]> ExtractColorsFromImage(string imagePath)
        {
            try
            {
                using var image = await SixLabors.ImageSharp.Image.LoadAsync<Rgb24>(imagePath);
                var colors = new List<ColorData>();

                // 画像から左上→右下の順序でピクセルを読み取り
                for (int y = 0; y < image.Height; y++)
                {
                    for (int x = 0; x < image.Width; x++)
                    {
                        var pixel = image[x, y];
                        
                        // RGBからHSVに変換
                        var hsv = _colorMapper.ConvertRgbToHsv(pixel.R, pixel.G, pixel.B);
                        
                        colors.Add(new ColorData
                        {
                            Hue = hsv.H,
                            Saturation = hsv.S,
                            Value = hsv.V,
                            X = x,
                            Y = y
                        });
                    }
                }

                return colors.ToArray();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"画像読み込み中にエラーが発生しました: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 25,000分割データに色データをサンプリング
        /// 音声の25,000セグメントに対応させるため
        /// </summary>
        /// <param name="colorData">元の色データ配列</param>
        /// <param name="targetSegments">目標セグメント数（デフォルト25,000）</param>
        /// <returns>サンプリングされた色データ配列</returns>
        public ColorData[] SampleColorData(ColorData[] colorData, int targetSegments = 25000)
        {
            if (colorData.Length == 0)
                return Array.Empty<ColorData>();

            if (colorData.Length <= targetSegments)
            {
                // 元データが少ない場合は補間
                var result = new ColorData[targetSegments];
                for (int i = 0; i < targetSegments; i++)
                {
                    var sourceIndex = (int)((long)i * colorData.Length / targetSegments);
                    sourceIndex = Math.Min(sourceIndex, colorData.Length - 1);
                    result[i] = colorData[sourceIndex];
                }
                return result;
            }
            else
            {
                // 元データが多い場合はダウンサンプリング
                var result = new ColorData[targetSegments];
                for (int i = 0; i < targetSegments; i++)
                {
                    var sourceIndex = (int)((long)i * colorData.Length / targetSegments);
                    sourceIndex = Math.Min(sourceIndex, colorData.Length - 1);
                    result[i] = colorData[sourceIndex];
                }
                return result;
            }
        }

        /// <summary>
        /// 画像ファイルを指定フォーマットで保存
        /// </summary>
        /// <param name="image">保存する画像</param>
        /// <param name="filePath">保存先パス</param>
        /// <param name="format">画像フォーマット（png, jpeg）</param>
        public async Task SaveImageAsync(SixLabors.ImageSharp.Image image, string filePath, string format = "png")
        {
            try
            {
                switch (format.ToLower())
                {
                    case "png":
                        await image.SaveAsPngAsync(filePath);
                        break;
                    case "jpg":
                    case "jpeg":
                        await image.SaveAsJpegAsync(filePath);
                        break;
                    default:
                        throw new ArgumentException($"サポートされていない画像フォーマット: {format}");
                }
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"画像保存中にエラーが発生しました: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// 画像から統計情報を取得
        /// APIレスポンスの分析情報として使用
        /// </summary>
        /// <param name="colorData">色データ配列</param>
        /// <returns>画像分析情報</returns>
        public ImageAnalysisInfo AnalyzeImage(ColorData[] colorData)
        {
            if (colorData.Length == 0)
            {
                return new ImageAnalysisInfo();
            }

            // 平均値を計算
            var averageHue = colorData.Average(c => c.Hue);
            var averageSaturation = colorData.Average(c => c.Saturation);
            var averageValue = colorData.Average(c => c.Value);

            // 支配的な色（最も多く現れる色相の範囲）
            var dominantColors = GetDominantColors(colorData);

            // 複雑度（色相の分散）
            var hueVariance = colorData.Select(c => Math.Pow(c.Hue - averageHue, 2)).Average();
            var complexity = hueVariance < 100 ? "low" : hueVariance < 1000 ? "medium" : "high";

            return new ImageAnalysisInfo
            {
                AverageHue = Math.Round(averageHue, 1),
                AverageSaturation = Math.Round(averageSaturation, 1),
                AverageBrightness = Math.Round(averageValue, 1),
                DominantColors = dominantColors,
                Complexity = complexity,
                Symmetry = CalculateSymmetry(colorData) // 簡易対称性計算
            };
        }

        /// <summary>
        /// 支配的な色を抽出（上位3色）
        /// </summary>
        private string[] GetDominantColors(ColorData[] colorData)
        {
            // 色相を30度単位でグループ化
            var hueGroups = colorData.GroupBy(c => (int)(c.Hue / 30) * 30)
                                    .OrderByDescending(g => g.Count())
                                    .Take(3)
                                    .ToList();

            var dominantColors = new List<string>();
            foreach (var group in hueGroups)
            {
                var avgColor = new ColorData
                {
                    Hue = group.Average(c => c.Hue),
                    Saturation = group.Average(c => c.Saturation),
                    Value = group.Average(c => c.Value)
                };
                
                var rgb = _colorMapper.ConvertHsvToRgb(avgColor.Hue, avgColor.Saturation, avgColor.Value);
                dominantColors.Add($"#{rgb.R:X2}{rgb.G:X2}{rgb.B:X2}");
            }

            return dominantColors.ToArray();
        }

        /// <summary>
        /// 簡易対称性計算（0-1の値）
        /// </summary>
        private double CalculateSymmetry(ColorData[] colorData)
        {
            // 簡易実装：色相の分布の均等性を計算
            var hueDistribution = new int[12]; // 30度刻みで12分割
            
            foreach (var color in colorData)
            {
                var bucket = (int)(color.Hue / 30) % 12;
                hueDistribution[bucket]++;
            }

            // 分布の均等性（エントロピーベース）
            var total = colorData.Length;
            var entropy = 0.0;
            
            foreach (var count in hueDistribution)
            {
                if (count > 0)
                {
                    var probability = (double)count / total;
                    entropy -= probability * Math.Log(probability, 2);
                }
            }

            // 最大エントロピーで正規化（0-1の範囲）
            var maxEntropy = Math.Log(12, 2);
            return Math.Round(entropy / maxEntropy, 2);
        }
    }

    /// <summary>
    /// 画像分析情報
    /// </summary>
    public class ImageAnalysisInfo
    {
        public double AverageHue { get; set; }
        public double AverageSaturation { get; set; }
        public double AverageBrightness { get; set; }
        public string[] DominantColors { get; set; } = Array.Empty<string>();
        public string Complexity { get; set; } = "medium";
        public double Symmetry { get; set; }
    }
}