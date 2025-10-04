using MediaConverter.Core.Audio;
using MediaConverter.Core.Image;
using MediaConverter.Core.Conversion;
using MediaConverter.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;

namespace MediaConverter.API.Tests
{
    /// <summary>
    /// 可逆性テストプログラム
    /// 画像→音声→画像の変換での情報損失を分析
    /// </summary>
    public class ReversibilityTester
    {
        private readonly ImageGenerator _imageGenerator;
        private readonly ColorMapper _colorMapper;
        private readonly AudioAnalyzer _audioAnalyzer;

        public ReversibilityTester()
        {
            _imageGenerator = new ImageGenerator();
            _colorMapper = new ColorMapper();
            _audioAnalyzer = new AudioAnalyzer();
        }

        public async Task<ReversibilityResult> TestImageReversibility(string imagePath)
        {
            var result = new ReversibilityResult();

            try
            {
                Console.WriteLine($"=== 可逆性テスト開始: {imagePath} ===");

                // 1. 元画像を読み込み
                using var originalImage = await SixLabors.ImageSharp.Image.LoadAsync<Rgb24>(imagePath);
                result.OriginalWidth = originalImage.Width;
                result.OriginalHeight = originalImage.Height;
                Console.WriteLine($"元画像サイズ: {originalImage.Width}x{originalImage.Height}");

                // 2. 画像→色データ
                var originalColors = await _imageGenerator.ExtractColorsFromImage(imagePath);
                var sampledColors = _imageGenerator.SampleColorData(originalColors, 25000);
                
                Console.WriteLine($"色データ数: {originalColors.Length} → サンプリング後: {sampledColors.Length}");
                PrintColorStatistics("元画像色統計", sampledColors);

                // 3. 色データ→音響特徴量
                var audioFeatures = _colorMapper.ConvertColorToAudio(sampledColors, 10.0);
                PrintAudioStatistics("変換後音響特徴量", audioFeatures);

                // 4. 音響特徴量→色データ（逆変換）
                var reconstructedColors = _colorMapper.ConvertAudioToColor(audioFeatures);
                PrintColorStatistics("逆変換後色統計", reconstructedColors);

                // 5. 色データ→画像
                var reconstructedImage = await _imageGenerator.GenerateImage(reconstructedColors, originalImage.Width, originalImage.Height);
                
                // 6. 統計比較
                result.ColorLoss = CalculateColorLoss(sampledColors, reconstructedColors);
                Console.WriteLine($"色情報損失: {result.ColorLoss:F2}%");

                // 7. 画像を保存
                var outputPath = imagePath.Replace(".jpeg", "_reconstructed.png").Replace(".jpg", "_reconstructed.png");
                await reconstructedImage.SaveAsPngAsync(outputPath);
                result.ReconstructedImagePath = outputPath;

                Console.WriteLine($"復元画像保存: {outputPath}");
                Console.WriteLine("=== テスト完了 ===\n");

                return result;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"エラー: {ex.Message}");
                result.Error = ex.Message;
                return result;
            }
        }

        private void PrintColorStatistics(string label, ColorData[] colors)
        {
            if (colors.Length == 0) return;

            var avgHue = colors.Average(c => c.Hue);
            var avgSat = colors.Average(c => c.Saturation);
            var avgVal = colors.Average(c => c.Value);
            
            var hueStd = Math.Sqrt(colors.Select(c => Math.Pow(c.Hue - avgHue, 2)).Average());
            var satStd = Math.Sqrt(colors.Select(c => Math.Pow(c.Saturation - avgSat, 2)).Average());
            var valStd = Math.Sqrt(colors.Select(c => Math.Pow(c.Value - avgVal, 2)).Average());

            Console.WriteLine($"{label}:");
            Console.WriteLine($"  色相: 平均={avgHue:F1}°, 標準偏差={hueStd:F1}°");
            Console.WriteLine($"  彩度: 平均={avgSat:F1}%, 標準偏差={satStd:F1}%");
            Console.WriteLine($"  明度: 平均={avgVal:F1}%, 標準偏差={valStd:F1}%");
        }

        private void PrintAudioStatistics(string label, AudioFeatures[] features)
        {
            if (features.Length == 0) return;

            var avgVol = features.Average(f => f.Volume);
            var avgPitch = features.Average(f => f.Pitch);
            var avgTimbre = features.Average(f => f.Timbre);
            
            var volStd = Math.Sqrt(features.Select(f => Math.Pow(f.Volume - avgVol, 2)).Average());
            var pitchStd = Math.Sqrt(features.Select(f => Math.Pow(f.Pitch - avgPitch, 2)).Average());
            var timbreStd = Math.Sqrt(features.Select(f => Math.Pow(f.Timbre - avgTimbre, 2)).Average());

            Console.WriteLine($"{label}:");
            Console.WriteLine($"  音量: 平均={avgVol:F1}, 標準偏差={volStd:F1}");
            Console.WriteLine($"  音程: 平均={avgPitch:F1}, 標準偏差={pitchStd:F1}");
            Console.WriteLine($"  音色: 平均={avgTimbre:F1}, 標準偏差={timbreStd:F1}");
        }

        private double CalculateColorLoss(ColorData[] original, ColorData[] reconstructed)
        {
            if (original.Length != reconstructed.Length) 
            {
                Console.WriteLine($"警告: データ数が異なります ({original.Length} vs {reconstructed.Length})");
                return 100.0;
            }

            double totalLoss = 0;
            for (int i = 0; i < Math.Min(original.Length, reconstructed.Length); i++)
            {
                var hueDiff = Math.Abs(original[i].Hue - reconstructed[i].Hue);
                var satDiff = Math.Abs(original[i].Saturation - reconstructed[i].Saturation);
                var valDiff = Math.Abs(original[i].Value - reconstructed[i].Value);

                // 色相は循環なので180度以上の差は360度から引く
                if (hueDiff > 180) hueDiff = 360 - hueDiff;
                
                totalLoss += (hueDiff / 180.0 + satDiff / 100.0 + valDiff / 100.0) / 3.0;
            }

            return (totalLoss / original.Length) * 100.0;
        }

        public static async Task Main(string[] args)
        {
            var tester = new ReversibilityTester();
            var imagePath = "/Users/ishige/src/media_converter/image/images.jpeg";
            
            if (!File.Exists(imagePath))
            {
                Console.WriteLine($"テスト画像が見つかりません: {imagePath}");
                return;
            }

            var result = await tester.TestImageReversibility(imagePath);
            
            if (result.Error == null)
            {
                Console.WriteLine("\n=== 結果サマリー ===");
                Console.WriteLine($"色情報損失: {result.ColorLoss:F2}%");
                Console.WriteLine($"復元画像: {result.ReconstructedImagePath}");
            }
        }
    }

    public class ReversibilityResult
    {
        public int OriginalWidth { get; set; }
        public int OriginalHeight { get; set; }
        public double ColorLoss { get; set; }
        public string? ReconstructedImagePath { get; set; }
        public string? Error { get; set; }
    }
}