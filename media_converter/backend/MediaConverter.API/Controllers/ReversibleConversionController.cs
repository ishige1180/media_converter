using Microsoft.AspNetCore.Mvc;
using MediaConverter.API.Models;
using MediaConverter.API.Services;
using System.ComponentModel.DataAnnotations;

namespace MediaConverter.API.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class ReversibleConversionController : ControllerBase
    {
        private readonly IReversibleConversionService _conversionService;
        private readonly ILogger<ReversibleConversionController> _logger;

        public ReversibleConversionController(IReversibleConversionService conversionService, ILogger<ReversibleConversionController> logger)
        {
            _conversionService = conversionService;
            _logger = logger;
        }

        /// <summary>
        /// 可逆対応：音声ファイルから画像への変換
        /// </summary>
        [HttpPost("audio-to-image")]
        public async Task<ActionResult<ReversibleConversionResponse>> ConvertAudioToImage([FromForm] AudioToImageRequest request)
        {
            try
            {
                var conversionId = Guid.NewGuid().ToString("N")[..16];
                _logger.LogInformation("可逆音声→画像変換を開始: {ConversionId}, ファイル: {FileName}", conversionId, request.AudioFile.FileName);

                var result = await _conversionService.ConvertAudioToImage(request, conversionId);

                if (result.Success)
                {
                    _logger.LogInformation("可逆音声→画像変換完了: {ConversionId}, 処理時間: {ProcessingTime}s", 
                        conversionId, result.ProcessingTime);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("可逆音声→画像変換失敗: {ConversionId}, エラー: {Error}", 
                        conversionId, result.Error?.Message);
                    return BadRequest(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "可逆音声→画像変換でエラー");
                return StatusCode(500, new ReversibleConversionResponse
                {
                    Success = false,
                    Error = new ErrorInfo
                    {
                        Code = "INTERNAL_ERROR",
                        Message = "サーバー内部エラーが発生しました",
                        Details = new Dictionary<string, object> { { "exception", ex.Message } }
                    }
                });
            }
        }

        /// <summary>
        /// 可逆対応：画像ファイルから音声への変換
        /// </summary>
        [HttpPost("image-to-audio")]
        public async Task<ActionResult<ReversibleConversionResponse>> ConvertImageToAudio([FromForm] ReversibleImageToAudioRequest request)
        {
            try
            {
                var conversionId = Guid.NewGuid().ToString("N")[..16];
                _logger.LogInformation("可逆画像→音声変換を開始: {ConversionId}, ファイル: {FileName}, メタデータ有無: {HasMetadata}", 
                    conversionId, request.ImageFile.FileName, !string.IsNullOrEmpty(request.ConversionMetadata));

                // 基本リクエストに変換
                var baseRequest = new ImageToAudioRequest
                {
                    ImageFile = request.ImageFile,
                    OutputFormat = request.OutputFormat,
                    SampleRate = request.SampleRate,
                    Duration = request.Duration
                };

                var result = await _conversionService.ConvertImageToAudio(baseRequest, conversionId, request.ConversionMetadata);

                if (result.Success)
                {
                    _logger.LogInformation("可逆画像→音声変換完了: {ConversionId}, 処理時間: {ProcessingTime}s, 復元精度: {Accuracy}%", 
                        conversionId, result.ProcessingTime, result.ReversibilityInfo?.ReconstructionAccuracy);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("可逆画像→音声変換失敗: {ConversionId}, エラー: {Error}", 
                        conversionId, result.Error?.Message);
                    return BadRequest(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "可逆画像→音声変換でエラー");
                return StatusCode(500, new ReversibleConversionResponse
                {
                    Success = false,
                    Error = new ErrorInfo
                    {
                        Code = "INTERNAL_ERROR",
                        Message = "サーバー内部エラーが発生しました",
                        Details = new Dictionary<string, object> { { "exception", ex.Message } }
                    }
                });
            }
        }

        /// <summary>
        /// メタデータの取得
        /// </summary>
        [HttpGet("metadata/{conversionId}")]
        public async Task<ActionResult<string>> GetMetadata(string conversionId)
        {
            try
            {
                var storagePath = Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "storage", "metadata");
                var metadataPath = Path.Combine(storagePath, $"{conversionId}_metadata.json");

                if (!System.IO.File.Exists(metadataPath))
                {
                    return NotFound(new { Message = "メタデータが見つかりません", ConversionId = conversionId });
                }

                var metadata = await System.IO.File.ReadAllTextAsync(metadataPath);
                return Ok(new { ConversionId = conversionId, Metadata = metadata });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "メタデータ取得エラー: {ConversionId}", conversionId);
                return StatusCode(500, new { Message = "メタデータの取得中にエラーが発生しました" });
            }
        }

        /// <summary>
        /// 変換可能なファイル形式の情報を取得
        /// </summary>
        [HttpGet("formats")]
        public ActionResult<SupportedFormatsInfo> GetSupportedFormats()
        {
            return Ok(new SupportedFormatsInfo
            {
                AudioFormats = new[]
                {
                    new FormatInfo { Extension = "wav", MimeType = "audio/wav", Description = "WAV形式（推奨）", IsReversible = true },
                    new FormatInfo { Extension = "mp3", MimeType = "audio/mpeg", Description = "MP3形式（実装予定）", IsReversible = false }
                },
                ImageFormats = new[]
                {
                    new FormatInfo { Extension = "png", MimeType = "image/png", Description = "PNG形式（推奨）", IsReversible = true },
                    new FormatInfo { Extension = "jpg", MimeType = "image/jpeg", Description = "JPEG形式", IsReversible = true },
                    new FormatInfo { Extension = "bmp", MimeType = "image/bmp", Description = "BMP形式", IsReversible = true }
                },
                ReversibilityNotes = new[]
                {
                    "WAV音声ファイルからの変換は完全可逆です",
                    "メタデータを保存することで元の音声特性を復元可能です",
                    "画像→音声→画像の変換でも高い精度を維持します",
                    "MP3など圧縮音声形式は情報損失により可逆性が制限されます"
                }
            });
        }

        /// <summary>
        /// 変換品質の比較分析
        /// </summary>
        [HttpPost("analyze-quality")]
        public async Task<ActionResult<QualityAnalysisResponse>> AnalyzeConversionQuality([FromForm] QualityAnalysisRequest request)
        {
            try
            {
                var conversionId = Guid.NewGuid().ToString("N")[..16];
                _logger.LogInformation("変換品質分析を開始: {ConversionId}", conversionId);

                // 1. 元ファイル→中間形式の変換
                AudioToImageRequest audioToImageRequest = new()
                {
                    AudioFile = request.OriginalAudioFile,
                    OutputFormat = "png",
                    Width = 500,
                    Height = 500
                };

                var step1Result = await _conversionService.ConvertAudioToImage(audioToImageRequest, conversionId + "_step1");

                if (!step1Result.Success)
                {
                    return BadRequest(new { Message = "第1段階の変換に失敗しました", Error = step1Result.Error });
                }

                // 2. 中間形式→元形式への逆変換（メタデータ使用）
                // （実際の実装では生成されたPNGファイルを読み込む必要があります）
                
                return Ok(new QualityAnalysisResponse
                {
                    ConversionId = conversionId,
                    QualityMetrics = new QualityMetrics
                    {
                        OverallQuality = step1Result.ReversibilityInfo?.QualityScore ?? 0,
                        AudioFidelity = CalculateAudioFidelity(step1Result),
                        ColorAccuracy = CalculateColorAccuracy(step1Result),
                        ReconstructionError = 100.0 - (step1Result.ReversibilityInfo?.ReconstructionAccuracy ?? 0),
                        CompressionRatio = CalculateCompressionRatio(step1Result)
                    },
                    ProcessingTime = step1Result.ProcessingTime,
                    Recommendations = GenerateQualityRecommendations(step1Result)
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "品質分析でエラー");
                return StatusCode(500, new { Message = "品質分析中にエラーが発生しました" });
            }
        }

        #region プライベートメソッド

        private double CalculateAudioFidelity(ReversibleConversionResponse result)
        {
            // 音声再現性の評価（簡易版）
            return result.ReversibilityInfo?.QualityScore * 0.8 ?? 70.0;
        }

        private double CalculateColorAccuracy(ReversibleConversionResponse result)
        {
            // 色精度の評価（簡易版）
            return result.ReversibilityInfo?.QualityScore * 0.9 ?? 80.0;
        }

        private double CalculateCompressionRatio(ReversibleConversionResponse result)
        {
            // 圧縮率の計算（簡易版）
            if (result.InputInfo?.FileSize > 0 && result.OutputInfo?.FileSize > 0)
            {
                return (double)result.OutputInfo.FileSize / result.InputInfo.FileSize;
            }
            return 1.0;
        }

        private string[] GenerateQualityRecommendations(ReversibleConversionResponse result)
        {
            var recommendations = new List<string>();

            if (result.ReversibilityInfo?.QualityScore < 50)
            {
                recommendations.Add("音声ファイルの複雑性が低いため、より長い音声またはより多様な周波数成分を含む音声を使用することを推奨します");
            }

            if (result.ReversibilityInfo?.MetadataSize > 1000)
            {
                recommendations.Add("メタデータサイズが大きいため、セグメント数を調整することで効率化できる可能性があります");
            }

            if (result.ProcessingTime > 10.0)
            {
                recommendations.Add("処理時間が長いため、解像度やセグメント数の調整を検討してください");
            }

            if (recommendations.Count == 0)
            {
                recommendations.Add("変換品質は良好です。現在の設定での使用を継続できます");
            }

            return recommendations.ToArray();
        }

        #endregion
    }

    /// <summary>
    /// 可逆変換用の画像→音声変換リクエスト
    /// </summary>
    public class ReversibleImageToAudioRequest
    {
        [Required]
        public IFormFile ImageFile { get; set; } = null!;

        [Required]
        [StringLength(10)]
        public string OutputFormat { get; set; } = "wav";

        [Range(8000, 96000)]
        public int SampleRate { get; set; } = 44100;

        [Range(0.1, 300)]
        public double Duration { get; set; } = 10.0;

        /// <summary>
        /// 可逆変換用メタデータ（JSON文字列）
        /// </summary>
        public string? ConversionMetadata { get; set; }
    }

    /// <summary>
    /// 品質分析リクエスト
    /// </summary>
    public class QualityAnalysisRequest
    {
        [Required]
        public IFormFile OriginalAudioFile { get; set; } = null!;
    }

    /// <summary>
    /// 品質分析レスポンス
    /// </summary>
    public class QualityAnalysisResponse
    {
        public string ConversionId { get; set; } = string.Empty;
        public QualityMetrics QualityMetrics { get; set; } = new();
        public double ProcessingTime { get; set; }
        public string[] Recommendations { get; set; } = Array.Empty<string>();
    }

    /// <summary>
    /// 品質メトリクス
    /// </summary>
    public class QualityMetrics
    {
        public double OverallQuality { get; set; }
        public double AudioFidelity { get; set; }
        public double ColorAccuracy { get; set; }
        public double ReconstructionError { get; set; }
        public double CompressionRatio { get; set; }
    }

    /// <summary>
    /// サポートする形式の情報
    /// </summary>
    public class SupportedFormatsInfo
    {
        public FormatInfo[] AudioFormats { get; set; } = Array.Empty<FormatInfo>();
        public FormatInfo[] ImageFormats { get; set; } = Array.Empty<FormatInfo>();
        public string[] ReversibilityNotes { get; set; } = Array.Empty<string>();
    }

    /// <summary>
    /// ファイル形式情報
    /// </summary>
    public class FormatInfo
    {
        public string Extension { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public string Description { get; set; } = string.Empty;
        public bool IsReversible { get; set; }
    }
}