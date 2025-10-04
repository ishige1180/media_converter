using Microsoft.AspNetCore.Mvc;
using MediaConverter.API.Services;
using System.ComponentModel.DataAnnotations;

namespace MediaConverter.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class DebugController : ControllerBase
    {
        private readonly DebugConversionService _debugService;
        private readonly ILogger<DebugController> _logger;

        public DebugController(DebugConversionService debugService, ILogger<DebugController> logger)
        {
            _debugService = debugService;
            _logger = logger;
        }

        /// <summary>
        /// 画像→音声→画像の変換品質をテスト
        /// </summary>
        [HttpPost("test-image-conversion")]
        public async Task<ActionResult<DebugResult>> TestImageConversion([FromForm] DebugRequest request)
        {
            try
            {
                var testId = Guid.NewGuid().ToString("N")[..8];
                _logger.LogInformation("画像変換デバッグテスト開始: {TestId}", testId);

                var result = await _debugService.TestImageToAudioToImage(request.ImageFile, testId);

                if (result.Success)
                {
                    _logger.LogInformation("画像変換デバッグテスト完了: {TestId}, 総合精度: {Accuracy}%", 
                        testId, result.QualityComparison?.OverallAccuracy);
                }

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "画像変換デバッグテストでエラー");
                return StatusCode(500, new { Message = "デバッグテスト中にエラーが発生しました", Details = ex.Message });
            }
        }

        /// <summary>
        /// 簡易的な画像の色情報確認
        /// </summary>
        [HttpPost("analyze-image-colors")]
        public async Task<ActionResult<ImageColorAnalysis>> AnalyzeImageColors([FromForm] DebugRequest request)
        {
            try
            {
                var testId = Guid.NewGuid().ToString("N")[..8];
                var storagePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "storage", "debug");
                Directory.CreateDirectory(storagePath);

                // 画像を一時保存
                var tempPath = Path.Combine(storagePath, $"{testId}_temp.png");
                using (var fileStream = new FileStream(tempPath, FileMode.Create))
                {
                    await request.ImageFile.CopyToAsync(fileStream);
                }

                // 色データを抽出
                var imageGenerator = new MediaConverter.Core.Image.ImageGenerator();
                var colors = await imageGenerator.ExtractColorsFromImage(tempPath);

                // 統計情報を計算
                var analysis = new ImageColorAnalysis
                {
                    TotalPixels = colors.Length,
                    AverageHue = colors.Length > 0 ? colors.Average(c => c.Hue) : 0,
                    AverageSaturation = colors.Length > 0 ? colors.Average(c => c.Saturation) : 0,
                    AverageValue = colors.Length > 0 ? colors.Average(c => c.Value) : 0,
                    ColorSample = colors.Take(20).Select(c => new ColorSample
                    {
                        Hue = Math.Round(c.Hue, 1),
                        Saturation = Math.Round(c.Saturation, 1),
                        Value = Math.Round(c.Value, 1),
                        X = c.X,
                        Y = c.Y
                    }).ToArray(),
                    HueDistribution = CalculateHueDistribution(colors),
                    SaturationStats = CalculateStats(colors.Select(c => c.Saturation)),
                    ValueStats = CalculateStats(colors.Select(c => c.Value))
                };

                // 一時ファイル削除
                System.IO.File.Delete(tempPath);

                return Ok(analysis);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "画像色分析でエラー");
                return StatusCode(500, new { Message = "画像色分析中にエラーが発生しました", Details = ex.Message });
            }
        }

        /// <summary>
        /// 色相分布を計算
        /// </summary>
        private HueDistribution CalculateHueDistribution(MediaConverter.Core.Models.ColorData[] colors)
        {
            var buckets = new int[12]; // 30度刻みで12分割
            foreach (var color in colors)
            {
                var bucket = Math.Min(11, (int)(color.Hue / 30));
                buckets[bucket]++;
            }

            return new HueDistribution
            {
                Red = buckets[0] + buckets[11], // 330-30度
                Orange = buckets[1],           // 30-60度
                Yellow = buckets[2],           // 60-90度
                YellowGreen = buckets[3],      // 90-120度
                Green = buckets[4],            // 120-150度
                BlueGreen = buckets[5],        // 150-180度
                Cyan = buckets[6],             // 180-210度
                Blue = buckets[7],             // 210-240度
                Purple = buckets[8],           // 240-270度
                Magenta = buckets[9],          // 270-300度
                Pink = buckets[10]             // 300-330度
            };
        }

        /// <summary>
        /// 統計値を計算
        /// </summary>
        private ColorStats CalculateStats(IEnumerable<double> values)
        {
            var array = values.ToArray();
            if (array.Length == 0)
            {
                return new ColorStats();
            }

            var sorted = array.OrderBy(x => x).ToArray();
            return new ColorStats
            {
                Min = sorted.First(),
                Max = sorted.Last(),
                Average = array.Average(),
                Median = sorted.Length % 2 == 0 
                    ? (sorted[sorted.Length / 2 - 1] + sorted[sorted.Length / 2]) / 2 
                    : sorted[sorted.Length / 2],
                StandardDeviation = Math.Sqrt(array.Select(x => Math.Pow(x - array.Average(), 2)).Average())
            };
        }
    }

    /// <summary>
    /// デバッグ用リクエスト
    /// </summary>
    public class DebugRequest
    {
        [Required]
        public IFormFile ImageFile { get; set; } = null!;
    }

    /// <summary>
    /// 画像色分析結果
    /// </summary>
    public class ImageColorAnalysis
    {
        public int TotalPixels { get; set; }
        public double AverageHue { get; set; }
        public double AverageSaturation { get; set; }
        public double AverageValue { get; set; }
        public ColorSample[] ColorSample { get; set; } = Array.Empty<ColorSample>();
        public HueDistribution HueDistribution { get; set; } = new();
        public ColorStats SaturationStats { get; set; } = new();
        public ColorStats ValueStats { get; set; } = new();
    }

    /// <summary>
    /// 色サンプル
    /// </summary>
    public class ColorSample
    {
        public double Hue { get; set; }
        public double Saturation { get; set; }
        public double Value { get; set; }
        public int X { get; set; }
        public int Y { get; set; }
    }

    /// <summary>
    /// 色相分布
    /// </summary>
    public class HueDistribution
    {
        public int Red { get; set; }
        public int Orange { get; set; }
        public int Yellow { get; set; }
        public int YellowGreen { get; set; }
        public int Green { get; set; }
        public int BlueGreen { get; set; }
        public int Cyan { get; set; }
        public int Blue { get; set; }
        public int Purple { get; set; }
        public int Magenta { get; set; }
        public int Pink { get; set; }
    }

    /// <summary>
    /// 色統計
    /// </summary>
    public class ColorStats
    {
        public double Min { get; set; }
        public double Max { get; set; }
        public double Average { get; set; }
        public double Median { get; set; }
        public double StandardDeviation { get; set; }
    }
}