using MediaConverter.API.Models;
using MediaConverter.Core.Audio;
using MediaConverter.Core.Image;
using MediaConverter.Core.Conversion;
using MediaConverter.Core.Models;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.PixelFormats;
using System.Diagnostics;

namespace MediaConverter.API.Services
{
    /// <summary>
    /// デバッグログ付きの変換サービス（画像→音声→画像の問題解決用）
    /// </summary>
    public class DebugConversionService
    {
        private readonly AudioAnalyzer _audioAnalyzer;
        private readonly ImageGenerator _imageGenerator;
        private readonly ColorMapper _colorMapper;
        private readonly ILogger<DebugConversionService> _logger;
        private readonly string _storagePath;

        public DebugConversionService(ILogger<DebugConversionService> logger, IConfiguration configuration)
        {
            _audioAnalyzer = new AudioAnalyzer();
            _imageGenerator = new ImageGenerator();
            _colorMapper = new ColorMapper();
            _logger = logger;
            _storagePath = configuration.GetValue<string>("StoragePath") ?? 
                          Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "storage");

            Directory.CreateDirectory(Path.Combine(_storagePath, "debug"));
        }

        /// <summary>
        /// 画像→音声→画像の完全テスト（デバッグログ付き）
        /// </summary>
        public async Task<DebugResult> TestImageToAudioToImage(IFormFile imageFile, string testId)
        {
            var result = new DebugResult { TestId = testId };
            var stopwatch = Stopwatch.StartNew();

            try
            {
                _logger.LogInformation("=== デバッグテスト開始: {TestId} ===", testId);

                // Step 1: 元画像を保存
                var originalImagePath = Path.Combine(_storagePath, "debug", $"{testId}_original.png");
                using (var fileStream = new FileStream(originalImagePath, FileMode.Create))
                {
                    await imageFile.CopyToAsync(fileStream);
                }

                // Step 2: 色データ抽出
                var originalColors = await _imageGenerator.ExtractColorsFromImage(originalImagePath);
                _logger.LogInformation("抽出された色データ数: {Count}", originalColors.Length);
                
                LogColorDataSample("元画像の色データ", originalColors.Take(10).ToArray());
                result.OriginalColorCount = originalColors.Length;

                // Step 3: 音響用にサンプリング
                var sampledColors = _imageGenerator.SampleColorData(originalColors, 25000);
                _logger.LogInformation("サンプリング後の色データ数: {Count}", sampledColors.Length);
                
                LogColorDataSample("サンプリング後の色データ", sampledColors.Take(10).ToArray());
                result.SampledColorCount = sampledColors.Length;

                // Step 4: 音響特徴量に変換（修正版）
                var audioFeatures = ConvertColorToAudioFixed(sampledColors, 10.0); // 10秒固定
                _logger.LogInformation("生成された音響特徴量数: {Count}", audioFeatures.Length);
                
                LogAudioFeaturesSample("音響特徴量", audioFeatures.Take(10).ToArray());
                result.AudioFeaturesCount = audioFeatures.Length;

                // Step 5: 音響特徴量から色データに再変換
                var reconstructedColors = _colorMapper.ConvertAudioToColor(audioFeatures);
                _logger.LogInformation("再構築された色データ数: {Count}", reconstructedColors.Length);
                
                LogColorDataSample("再構築された色データ", reconstructedColors.Take(10).ToArray());
                result.ReconstructedColorCount = reconstructedColors.Length;

                // Step 6: 画像を再生成
                var reconstructedImage = await _imageGenerator.GenerateImage(reconstructedColors, 500, 500);
                var reconstructedImagePath = Path.Combine(_storagePath, "debug", $"{testId}_reconstructed.png");
                await _imageGenerator.SaveImageAsync(reconstructedImage, reconstructedImagePath);

                // Step 7: 品質比較
                result.QualityComparison = CompareColorData(originalColors, reconstructedColors);
                
                stopwatch.Stop();
                result.ProcessingTime = stopwatch.Elapsed.TotalSeconds;
                result.Success = true;
                result.ReconstructedImagePath = reconstructedImagePath;

                _logger.LogInformation("=== デバッグテスト完了: {TestId}, 処理時間: {ProcessingTime}s ===", 
                    testId, result.ProcessingTime);

                return result;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "デバッグテストでエラー: {TestId}", testId);
                result.Success = false;
                result.ErrorMessage = ex.Message;
                return result;
            }
        }

        /// <summary>
        /// 修正版：色データを音響特徴量に変換（適切な時間設定）
        /// </summary>
        private AudioFeatures[] ConvertColorToAudioFixed(ColorData[] colors, double totalDurationSeconds)
        {
            var segmentDuration = totalDurationSeconds / colors.Length;
            
            return colors.Select((c, index) => new AudioFeatures
            {
                Volume = Math.Max(0.0, Math.Min(100.0, c.Saturation)),     // 彩度 → 音の大きさ
                Pitch = Math.Max(0.0, Math.Min(100.0, c.Value)),            // 明度 → 音程
                Timbre = Math.Max(0.0, Math.Min(100.0, (c.Hue / 360.0) * 100.0)), // 色相 → 音色
                StartTime = index * segmentDuration,
                EndTime = (index + 1) * segmentDuration
            }).ToArray();
        }

        /// <summary>
        /// 色データのサンプルをログ出力
        /// </summary>
        private void LogColorDataSample(string label, ColorData[] colors)
        {
            _logger.LogInformation("{Label} サンプル:", label);
            foreach (var color in colors)
            {
                _logger.LogInformation("  H:{Hue:F1}° S:{Saturation:F1}% V:{Value:F1}%", 
                    color.Hue, color.Saturation, color.Value);
            }
        }

        /// <summary>
        /// 音響特徴量のサンプルをログ出力
        /// </summary>
        private void LogAudioFeaturesSample(string label, AudioFeatures[] features)
        {
            _logger.LogInformation("{Label} サンプル:", label);
            foreach (var feature in features)
            {
                _logger.LogInformation("  Vol:{Volume:F1} Pitch:{Pitch:F1} Timbre:{Timbre:F1} Time:{StartTime:F3}-{EndTime:F3}s", 
                    feature.Volume, feature.Pitch, feature.Timbre, feature.StartTime, feature.EndTime);
            }
        }

        /// <summary>
        /// 色データの品質比較
        /// </summary>
        private QualityComparison CompareColorData(ColorData[] original, ColorData[] reconstructed)
        {
            if (original.Length == 0 || reconstructed.Length == 0)
            {
                return new QualityComparison();
            }

            // サンプリング（同じ数に合わせる）
            var sampleCount = Math.Min(1000, Math.Min(original.Length, reconstructed.Length));
            var originalSample = SampleColorData(original, sampleCount);
            var reconstructedSample = SampleColorData(reconstructed, sampleCount);

            // 各成分の平均二乗誤差を計算
            var hueError = 0.0;
            var saturationError = 0.0;
            var valueError = 0.0;

            for (int i = 0; i < sampleCount; i++)
            {
                // 色相は循環値なので特別な処理
                var hueDiff = Math.Abs(originalSample[i].Hue - reconstructedSample[i].Hue);
                if (hueDiff > 180) hueDiff = 360 - hueDiff; // 最短経路
                hueError += hueDiff * hueDiff;

                saturationError += Math.Pow(originalSample[i].Saturation - reconstructedSample[i].Saturation, 2);
                valueError += Math.Pow(originalSample[i].Value - reconstructedSample[i].Value, 2);
            }

            hueError = Math.Sqrt(hueError / sampleCount);
            saturationError = Math.Sqrt(saturationError / sampleCount);
            valueError = Math.Sqrt(valueError / sampleCount);

            // 精度スコア（100 - 誤差の割合）
            var hueAccuracy = Math.Max(0, 100 - (hueError / 180 * 100));
            var saturationAccuracy = Math.Max(0, 100 - saturationError);
            var valueAccuracy = Math.Max(0, 100 - valueError);
            var overallAccuracy = (hueAccuracy + saturationAccuracy + valueAccuracy) / 3;

            return new QualityComparison
            {
                HueAccuracy = Math.Round(hueAccuracy, 2),
                SaturationAccuracy = Math.Round(saturationAccuracy, 2),
                ValueAccuracy = Math.Round(valueAccuracy, 2),
                OverallAccuracy = Math.Round(overallAccuracy, 2),
                HueError = Math.Round(hueError, 2),
                SaturationError = Math.Round(saturationError, 2),
                ValueError = Math.Round(valueError, 2)
            };
        }

        /// <summary>
        /// 色データの均等サンプリング
        /// </summary>
        private ColorData[] SampleColorData(ColorData[] colors, int targetCount)
        {
            if (colors.Length <= targetCount) return colors;

            var result = new ColorData[targetCount];
            for (int i = 0; i < targetCount; i++)
            {
                var sourceIndex = (int)((long)i * colors.Length / targetCount);
                sourceIndex = Math.Min(sourceIndex, colors.Length - 1);
                result[i] = colors[sourceIndex];
            }
            return result;
        }
    }

    /// <summary>
    /// デバッグ結果
    /// </summary>
    public class DebugResult
    {
        public string TestId { get; set; } = string.Empty;
        public bool Success { get; set; }
        public string? ErrorMessage { get; set; }
        public double ProcessingTime { get; set; }
        
        public int OriginalColorCount { get; set; }
        public int SampledColorCount { get; set; }
        public int AudioFeaturesCount { get; set; }
        public int ReconstructedColorCount { get; set; }
        
        public QualityComparison? QualityComparison { get; set; }
        public string? ReconstructedImagePath { get; set; }
    }

    /// <summary>
    /// 品質比較結果
    /// </summary>
    public class QualityComparison
    {
        public double HueAccuracy { get; set; }
        public double SaturationAccuracy { get; set; }
        public double ValueAccuracy { get; set; }
        public double OverallAccuracy { get; set; }
        
        public double HueError { get; set; }
        public double SaturationError { get; set; }
        public double ValueError { get; set; }
    }
}