using Microsoft.AspNetCore.Mvc;
using MediaConverter.API.Models;
using MediaConverter.API.Services;
using System.ComponentModel.DataAnnotations;

namespace MediaConverter.API.Controllers
{
    [ApiController]
    [Route("api/convert")]
    public class ConversionController : ControllerBase
    {
        private readonly IConversionService _conversionService;
        private readonly ILogger<ConversionController> _logger;

        public ConversionController(IConversionService conversionService, ILogger<ConversionController> logger)
        {
            _conversionService = conversionService;
            _logger = logger;
        }

        /// <summary>
        /// 画像ファイルを音声に変換
        /// </summary>
        /// <param name="request">変換リクエスト</param>
        /// <returns>変換結果</returns>
        [HttpPost("image-to-audio")]
        [RequestSizeLimit(10 * 1024 * 1024)] // 10MB制限
        public async Task<ActionResult<ConversionResponse>> ConvertImageToAudio([FromForm] ImageToAudioRequest request)
        {
            try
            {
                // リクエスト検証
                var validationResult = ValidateImageToAudioRequest(request);
                if (validationResult != null)
                    return BadRequest(validationResult);

                var conversionId = GenerateConversionId();
                _logger.LogInformation("画像→音声変換開始: {ConversionId}, ファイル名: {FileName}", 
                                     conversionId, request.ImageFile.FileName);

                var result = await _conversionService.ConvertImageToAudio(request, conversionId);

                if (result.Success)
                {
                    _logger.LogInformation("画像→音声変換完了: {ConversionId}, 処理時間: {ProcessingTime}秒", 
                                         conversionId, result.ProcessingTime);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("画像→音声変換失敗: {ConversionId}, エラー: {Error}", 
                                     conversionId, result.Error?.Message);
                    return UnprocessableEntity(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "画像→音声変換でAPIエラーが発生");
                return StatusCode(500, new ConversionResponse
                {
                    Success = false,
                    Error = new ErrorInfo
                    {
                        Code = "INTERNAL_ERROR",
                        Message = "サーバー内部エラーが発生しました"
                    }
                });
            }
        }

        /// <summary>
        /// 音声ファイルを画像に変換
        /// </summary>
        /// <param name="request">変換リクエスト</param>
        /// <returns>変換結果</returns>
        [HttpPost("audio-to-image")]
        [RequestSizeLimit(50 * 1024 * 1024)] // 50MB制限
        public async Task<ActionResult<ConversionResponse>> ConvertAudioToImage([FromForm] AudioToImageRequest request)
        {
            try
            {
                // リクエスト検証
                var validationResult = ValidateAudioToImageRequest(request);
                if (validationResult != null)
                    return BadRequest(validationResult);

                var conversionId = GenerateConversionId();
                _logger.LogInformation("音声→画像変換開始: {ConversionId}, ファイル名: {FileName}", 
                                     conversionId, request.AudioFile.FileName);

                var result = await _conversionService.ConvertAudioToImage(request, conversionId);

                if (result.Success)
                {
                    _logger.LogInformation("音声→画像変換完了: {ConversionId}, 処理時間: {ProcessingTime}秒", 
                                         conversionId, result.ProcessingTime);
                    return Ok(result);
                }
                else
                {
                    _logger.LogWarning("音声→画像変換失敗: {ConversionId}, エラー: {Error}", 
                                     conversionId, result.Error?.Message);
                    return UnprocessableEntity(result);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "音声→画像変換でAPIエラーが発生");
                return StatusCode(500, new ConversionResponse
                {
                    Success = false,
                    Error = new ErrorInfo
                    {
                        Code = "INTERNAL_ERROR",
                        Message = "サーバー内部エラーが発生しました"
                    }
                });
            }
        }

        private ConversionResponse? ValidateImageToAudioRequest(ImageToAudioRequest request)
        {
            if (request.ImageFile == null || request.ImageFile.Length == 0)
            {
                return CreateErrorResponse("MISSING_FILE", "画像ファイルが指定されていません");
            }

            if (request.ImageFile.Length > 10 * 1024 * 1024) // 10MB
            {
                return CreateErrorResponse("FILE_TOO_LARGE", "ファイルサイズが10MBを超えています", 
                    new Dictionary<string, object> 
                    { 
                        { "maxSize", "10MB" }, 
                        { "receivedSize", $"{request.ImageFile.Length / 1024 / 1024}MB" } 
                    });
            }

            var allowedImageTypes = new[] { "image/png", "image/jpeg", "image/jpg" };
            if (!allowedImageTypes.Contains(request.ImageFile.ContentType.ToLower()))
            {
                return CreateErrorResponse("INVALID_IMAGE_FORMAT", "サポートされていない画像形式です", 
                    new Dictionary<string, object> 
                    { 
                        { "supportedFormats", allowedImageTypes }, 
                        { "receivedFormat", request.ImageFile.ContentType } 
                    });
            }

            if (request.Duration < 1.0 || request.Duration > 300.0)
            {
                return CreateErrorResponse("INVALID_DURATION", "音声の長さは1.0秒から300.0秒の間で指定してください");
            }

            var allowedSampleRates = new[] { 22050, 44100, 48000 };
            if (!allowedSampleRates.Contains(request.SampleRate))
            {
                return CreateErrorResponse("INVALID_SAMPLE_RATE", "サポートされていないサンプリングレートです", 
                    new Dictionary<string, object> 
                    { 
                        { "supportedRates", allowedSampleRates }, 
                        { "receivedRate", request.SampleRate } 
                    });
            }

            var allowedFormats = new[] { "wav", "mp3" };
            if (!allowedFormats.Contains(request.OutputFormat.ToLower()))
            {
                return CreateErrorResponse("INVALID_OUTPUT_FORMAT", "サポートされていない出力形式です", 
                    new Dictionary<string, object> 
                    { 
                        { "supportedFormats", allowedFormats }, 
                        { "receivedFormat", request.OutputFormat } 
                    });
            }

            return null; // 検証OK
        }

        private ConversionResponse? ValidateAudioToImageRequest(AudioToImageRequest request)
        {
            if (request.AudioFile == null || request.AudioFile.Length == 0)
            {
                return CreateErrorResponse("MISSING_FILE", "音声ファイルが指定されていません");
            }

            if (request.AudioFile.Length > 50 * 1024 * 1024) // 50MB
            {
                return CreateErrorResponse("FILE_TOO_LARGE", "ファイルサイズが50MBを超えています", 
                    new Dictionary<string, object> 
                    { 
                        { "maxSize", "50MB" }, 
                        { "receivedSize", $"{request.AudioFile.Length / 1024 / 1024}MB" } 
                    });
            }

            var allowedAudioTypes = new[] { "audio/wav", "audio/wave", "audio/x-wav", "audio/mpeg", "audio/mp3" };
            if (!allowedAudioTypes.Contains(request.AudioFile.ContentType.ToLower()))
            {
                return CreateErrorResponse("INVALID_AUDIO_FORMAT", "サポートされていない音声形式です", 
                    new Dictionary<string, object> 
                    { 
                        { "supportedFormats", allowedAudioTypes }, 
                        { "receivedFormat", request.AudioFile.ContentType } 
                    });
            }

            if (request.Width < 100 || request.Width > 2000 || request.Height < 100 || request.Height > 2000)
            {
                return CreateErrorResponse("INVALID_IMAGE_SIZE", "画像サイズは100x100から2000x2000の間で指定してください");
            }

            var allowedFormats = new[] { "png", "jpeg", "jpg" };
            if (!allowedFormats.Contains(request.OutputFormat.ToLower()))
            {
                return CreateErrorResponse("INVALID_OUTPUT_FORMAT", "サポートされていない出力形式です", 
                    new Dictionary<string, object> 
                    { 
                        { "supportedFormats", allowedFormats }, 
                        { "receivedFormat", request.OutputFormat } 
                    });
            }

            return null; // 検証OK
        }

        private ConversionResponse CreateErrorResponse(string code, string message, Dictionary<string, object>? details = null)
        {
            return new ConversionResponse
            {
                Success = false,
                Error = new ErrorInfo
                {
                    Code = code,
                    Message = message,
                    Details = details
                }
            };
        }

        private string GenerateConversionId()
        {
            var timestamp = DateTime.UtcNow.ToString("yyyyMMdd_HHmmss");
            var randomId = Guid.NewGuid().ToString("N")[..8];
            return $"conv_{timestamp}_{randomId}";
        }
    }
}