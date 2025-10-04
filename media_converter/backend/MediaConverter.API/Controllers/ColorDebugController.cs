using Microsoft.AspNetCore.Mvc;
using MediaConverter.Core.Conversion;
using MediaConverter.Core.Models;
using MediaConverter.Core.Image;
using System.ComponentModel.DataAnnotations;

namespace MediaConverter.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ColorDebugController : ControllerBase
    {
        private readonly ILogger<ColorDebugController> _logger;
        private readonly string _storagePath;

        public ColorDebugController(ILogger<ColorDebugController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _storagePath = configuration.GetValue<string>("StoragePath") ?? 
                          Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "storage");
            Directory.CreateDirectory(Path.Combine(_storagePath, "debug"));
        }

        /// <summary>
        /// 色変換の各ステップを詳細にテスト
        /// </summary>
        [HttpPost("test-color-conversion")]
        public async Task<ActionResult<ColorConversionDebugResult>> TestColorConversion([FromForm] ColorDebugRequest request)
        {
            try
            {
                var testId = Guid.NewGuid().ToString("N")[..8];
                _logger.LogInformation("=== 色変換デバッグ開始: {TestId} ===", testId);

                var result = new ColorConversionDebugResult { TestId = testId };

                // 1. 画像を保存
                var imagePath = Path.Combine(_storagePath, "debug", $"{testId}_test.png");
                using (var fileStream = new FileStream(imagePath, FileMode.Create))
                {
                    await request.ImageFile.CopyToAsync(fileStream);
                }

                // 2. 画像から色データを抽出
                var imageGenerator = new ImageGenerator();
                var originalColors = await imageGenerator.ExtractColorsFromImage(imagePath);
                
                _logger.LogInformation("抽出された色データ数: {Count}", originalColors.Length);
                
                // 最初の10ピクセルの詳細ログ
                var sampleColors = originalColors.Take(10).ToArray();
                result.OriginalColorSample = LogAndReturnColorSample("元画像", sampleColors);

                // 3. 音響特徴量に変換
                var colorMapper = new ColorMapper();
                var audioFeatures = colorMapper.ConvertColorToAudio(originalColors, 10.0);
                
                _logger.LogInformation("生成された音響特徴量数: {Count}", audioFeatures.Length);
                result.AudioFeatureSample = LogAndReturnAudioSample("音響特徴量", audioFeatures.Take(10).ToArray());

                // 4. 色データに再変換
                var reconstructedColors = colorMapper.ConvertAudioToColor(audioFeatures);
                
                _logger.LogInformation("再構築された色データ数: {Count}", reconstructedColors.Length);
                result.ReconstructedColorSample = LogAndReturnColorSample("再構築色", reconstructedColors.Take(10).ToArray());

                // 5. RGB変換テスト
                result.RgbConversionTest = TestRgbConversion(sampleColors, colorMapper);

                // 6. HSV往復変換テスト
                result.HsvRoundTripTest = TestHsvRoundTrip(sampleColors, colorMapper);

                // 7. 品質比較
                result.QualityAnalysis = AnalyzeColorQuality(originalColors, reconstructedColors);

                // 8. 再構築画像を生成
                var reconstructedImage = await imageGenerator.GenerateImage(reconstructedColors, 500, 500);
                var reconstructedPath = Path.Combine(_storagePath, "debug", $"{testId}_reconstructed.png");
                await imageGenerator.SaveImageAsync(reconstructedImage, reconstructedPath);
                result.ReconstructedImagePath = reconstructedPath;

                _logger.LogInformation("=== 色変換デバッグ完了: {TestId} ===", testId);
                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "色変換デバッグでエラー");
                return StatusCode(500, new { Message = "デバッグ中にエラーが発生しました", Details = ex.Message });
            }
        }

        /// <summary>
        /// 色データサンプルをログ出力して返す
        /// </summary>
        private ColorSampleDebug[] LogAndReturnColorSample(string label, ColorData[] colors)
        {
            _logger.LogInformation("{Label} - 色データサンプル:", label);
            var samples = new ColorSampleDebug[colors.Length];
            
            for (int i = 0; i < colors.Length; i++)
            {
                var color = colors[i];
                samples[i] = new ColorSampleDebug
                {
                    Index = i,
                    Hue = Math.Round(color.Hue, 2),
                    Saturation = Math.Round(color.Saturation, 2),
                    Value = Math.Round(color.Value, 2),
                    X = color.X,
                    Y = color.Y
                };
                
                _logger.LogInformation("  [{Index}] H:{Hue:F2}° S:{Saturation:F2}% V:{Value:F2}% at ({X},{Y})", 
                    i, color.Hue, color.Saturation, color.Value, color.X, color.Y);
            }
            
            return samples;
        }

        /// <summary>
        /// 音響特徴量サンプルをログ出力して返す
        /// </summary>
        private AudioSampleDebug[] LogAndReturnAudioSample(string label, AudioFeatures[] features)
        {
            _logger.LogInformation("{Label} - 音響特徴量サンプル:", label);
            var samples = new AudioSampleDebug[features.Length];
            
            for (int i = 0; i < features.Length; i++)
            {
                var feature = features[i];
                samples[i] = new AudioSampleDebug
                {
                    Index = i,
                    Volume = Math.Round(feature.Volume, 2),
                    Pitch = Math.Round(feature.Pitch, 2),
                    Timbre = Math.Round(feature.Timbre, 2),
                    StartTime = Math.Round(feature.StartTime, 6),
                    EndTime = Math.Round(feature.EndTime, 6)
                };
                
                _logger.LogInformation("  [{Index}] Vol:{Volume:F2} Pitch:{Pitch:F2} Timbre:{Timbre:F2} Time:{StartTime:F6}-{EndTime:F6}s", 
                    i, feature.Volume, feature.Pitch, feature.Timbre, feature.StartTime, feature.EndTime);
            }
            
            return samples;
        }

        /// <summary>
        /// RGB変換の精度をテスト
        /// </summary>
        private RgbConversionTestResult TestRgbConversion(ColorData[] colors, ColorMapper mapper)
        {
            _logger.LogInformation("RGB変換テストを実行...");
            var testResult = new RgbConversionTestResult();
            
            foreach (var color in colors.Take(5))
            {
                // HSV → RGB
                var (r, g, b) = mapper.ConvertHsvToRgb(color.Hue, color.Saturation, color.Value);
                
                // RGB → HSV
                var (h, s, v) = mapper.ConvertRgbToHsv(r, g, b);
                
                var test = new RgbRoundTripTest
                {
                    OriginalH = Math.Round(color.Hue, 2),
                    OriginalS = Math.Round(color.Saturation, 2),
                    OriginalV = Math.Round(color.Value, 2),
                    RgbR = r,
                    RgbG = g,
                    RgbB = b,
                    ReconvertedH = Math.Round(h, 2),
                    ReconvertedS = Math.Round(s, 2),
                    ReconvertedV = Math.Round(v, 2),
                    HueError = Math.Round(Math.Abs(color.Hue - h), 2),
                    SaturationError = Math.Round(Math.Abs(color.Saturation - s), 2),
                    ValueError = Math.Round(Math.Abs(color.Value - v), 2)
                };
                
                testResult.Tests.Add(test);
                
                _logger.LogInformation("RGB往復テスト: H:{OriginalH}°→{ReconvertedH}° (誤差:{HueError}°) S:{OriginalS}%→{ReconvertedS}% (誤差:{SaturationError}%) V:{OriginalV}%→{ReconvertedV}% (誤差:{ValueError}%)", 
                    test.OriginalH, test.ReconvertedH, test.HueError, 
                    test.OriginalS, test.ReconvertedS, test.SaturationError,
                    test.OriginalV, test.ReconvertedV, test.ValueError);
            }
            
            testResult.AverageHueError = testResult.Tests.Average(t => t.HueError);
            testResult.AverageSaturationError = testResult.Tests.Average(t => t.SaturationError);
            testResult.AverageValueError = testResult.Tests.Average(t => t.ValueError);
            
            return testResult;
        }

        /// <summary>
        /// HSV往復変換テスト
        /// </summary>
        private HsvRoundTripTestResult TestHsvRoundTrip(ColorData[] colors, ColorMapper mapper)
        {
            _logger.LogInformation("HSV往復変換テストを実行...");
            var testResult = new HsvRoundTripTestResult();
            
            foreach (var color in colors.Take(5))
            {
                // 音響特徴量に変換
                var audioFeature = new AudioFeatures
                {
                    Volume = mapper.ConvertSaturationToVolume(color.Saturation),
                    Pitch = mapper.ConvertBrightnessToPitch(color.Value),
                    Timbre = mapper.ConvertHueToTimbre(color.Hue)
                };
                
                // 色データに再変換
                var reconstructed = new ColorData
                {
                    Hue = mapper.ConvertTimbreToHue(audioFeature.Timbre),
                    Saturation = mapper.ConvertVolumeToSaturation(audioFeature.Volume),
                    Value = mapper.ConvertPitchToBrightness(audioFeature.Pitch)
                };
                
                var test = new HsvRoundTripTest
                {
                    OriginalH = Math.Round(color.Hue, 2),
                    OriginalS = Math.Round(color.Saturation, 2),
                    OriginalV = Math.Round(color.Value, 2),
                    AudioVolume = Math.Round(audioFeature.Volume, 2),
                    AudioPitch = Math.Round(audioFeature.Pitch, 2),
                    AudioTimbre = Math.Round(audioFeature.Timbre, 2),
                    ReconstructedH = Math.Round(reconstructed.Hue, 2),
                    ReconstructedS = Math.Round(reconstructed.Saturation, 2),
                    ReconstructedV = Math.Round(reconstructed.Value, 2),
                    HueError = Math.Round(Math.Abs(color.Hue - reconstructed.Hue), 2),
                    SaturationError = Math.Round(Math.Abs(color.Saturation - reconstructed.Saturation), 2),
                    ValueError = Math.Round(Math.Abs(color.Value - reconstructed.Value), 2)
                };
                
                testResult.Tests.Add(test);
                
                _logger.LogInformation("HSV往復テスト: H:{OriginalH}°→{ReconstructedH}° (誤差:{HueError}°)", 
                    test.OriginalH, test.ReconstructedH, test.HueError);
            }
            
            testResult.AverageHueError = testResult.Tests.Average(t => t.HueError);
            testResult.AverageSaturationError = testResult.Tests.Average(t => t.SaturationError);
            testResult.AverageValueError = testResult.Tests.Average(t => t.ValueError);
            
            return testResult;
        }

        /// <summary>
        /// 色品質分析
        /// </summary>
        private ColorQualityAnalysis AnalyzeColorQuality(ColorData[] original, ColorData[] reconstructed)
        {
            var sampleSize = Math.Min(1000, Math.Min(original.Length, reconstructed.Length));
            var hueErrors = new List<double>();
            var saturationErrors = new List<double>();
            var valueErrors = new List<double>();
            
            for (int i = 0; i < sampleSize; i++)
            {
                var orig = original[i];
                var recon = reconstructed[i];
                
                // 色相の誤差（循環値考慮）
                var hueDiff = Math.Abs(orig.Hue - recon.Hue);
                if (hueDiff > 180) hueDiff = 360 - hueDiff;
                hueErrors.Add(hueDiff);
                
                saturationErrors.Add(Math.Abs(orig.Saturation - recon.Saturation));
                valueErrors.Add(Math.Abs(orig.Value - recon.Value));
            }
            
            return new ColorQualityAnalysis
            {
                SampleSize = sampleSize,
                AverageHueError = Math.Round(hueErrors.Average(), 2),
                AverageSaturationError = Math.Round(saturationErrors.Average(), 2),
                AverageValueError = Math.Round(valueErrors.Average(), 2),
                MaxHueError = Math.Round(hueErrors.Max(), 2),
                MaxSaturationError = Math.Round(saturationErrors.Max(), 2),
                MaxValueError = Math.Round(valueErrors.Max(), 2),
                HueAccuracy = Math.Round(100 - (hueErrors.Average() / 180 * 100), 2),
                SaturationAccuracy = Math.Round(100 - saturationErrors.Average(), 2),
                ValueAccuracy = Math.Round(100 - valueErrors.Average(), 2)
            };
        }
    }

    // デバッグ用のデータ構造
    public class ColorDebugRequest
    {
        [Required]
        public IFormFile ImageFile { get; set; } = null!;
    }

    public class ColorConversionDebugResult
    {
        public string TestId { get; set; } = string.Empty;
        public ColorSampleDebug[] OriginalColorSample { get; set; } = Array.Empty<ColorSampleDebug>();
        public AudioSampleDebug[] AudioFeatureSample { get; set; } = Array.Empty<AudioSampleDebug>();
        public ColorSampleDebug[] ReconstructedColorSample { get; set; } = Array.Empty<ColorSampleDebug>();
        public RgbConversionTestResult RgbConversionTest { get; set; } = new();
        public HsvRoundTripTestResult HsvRoundTripTest { get; set; } = new();
        public ColorQualityAnalysis QualityAnalysis { get; set; } = new();
        public string ReconstructedImagePath { get; set; } = string.Empty;
    }

    public class ColorSampleDebug
    {
        public int Index { get; set; }
        public double Hue { get; set; }
        public double Saturation { get; set; }
        public double Value { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
    }

    public class AudioSampleDebug
    {
        public int Index { get; set; }
        public double Volume { get; set; }
        public double Pitch { get; set; }
        public double Timbre { get; set; }
        public double StartTime { get; set; }
        public double EndTime { get; set; }
    }

    public class RgbConversionTestResult
    {
        public List<RgbRoundTripTest> Tests { get; set; } = new();
        public double AverageHueError { get; set; }
        public double AverageSaturationError { get; set; }
        public double AverageValueError { get; set; }
    }

    public class RgbRoundTripTest
    {
        public double OriginalH { get; set; }
        public double OriginalS { get; set; }
        public double OriginalV { get; set; }
        public byte RgbR { get; set; }
        public byte RgbG { get; set; }
        public byte RgbB { get; set; }
        public double ReconvertedH { get; set; }
        public double ReconvertedS { get; set; }
        public double ReconvertedV { get; set; }
        public double HueError { get; set; }
        public double SaturationError { get; set; }
        public double ValueError { get; set; }
    }

    public class HsvRoundTripTestResult
    {
        public List<HsvRoundTripTest> Tests { get; set; } = new();
        public double AverageHueError { get; set; }
        public double AverageSaturationError { get; set; }
        public double AverageValueError { get; set; }
    }

    public class HsvRoundTripTest
    {
        public double OriginalH { get; set; }
        public double OriginalS { get; set; }
        public double OriginalV { get; set; }
        public double AudioVolume { get; set; }
        public double AudioPitch { get; set; }
        public double AudioTimbre { get; set; }
        public double ReconstructedH { get; set; }
        public double ReconstructedS { get; set; }
        public double ReconstructedV { get; set; }
        public double HueError { get; set; }
        public double SaturationError { get; set; }
        public double ValueError { get; set; }
    }

    public class ColorQualityAnalysis
    {
        public int SampleSize { get; set; }
        public double AverageHueError { get; set; }
        public double AverageSaturationError { get; set; }
        public double AverageValueError { get; set; }
        public double MaxHueError { get; set; }
        public double MaxSaturationError { get; set; }
        public double MaxValueError { get; set; }
        public double HueAccuracy { get; set; }
        public double SaturationAccuracy { get; set; }
        public double ValueAccuracy { get; set; }
    }
}