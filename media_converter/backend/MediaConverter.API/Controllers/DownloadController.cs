using Microsoft.AspNetCore.Mvc;

namespace MediaConverter.API.Controllers
{
    [ApiController]
    [Route("api/download")]
    public class DownloadController : ControllerBase
    {
        private readonly ILogger<DownloadController> _logger;
        private readonly string _storagePath;

        public DownloadController(ILogger<DownloadController> logger, IConfiguration configuration)
        {
            _logger = logger;
            _storagePath = configuration.GetValue<string>("StoragePath") ?? 
                          Path.Combine(Directory.GetCurrentDirectory(), "..", "..", "storage");
        }

        /// <summary>
        /// 変換結果ファイルをダウンロード
        /// </summary>
        /// <param name="type">ファイルタイプ（audio または image）</param>
        /// <param name="conversionId">変換ID</param>
        /// <returns>ファイル</returns>
        [HttpGet("{type}/{conversionId}")]
        public async Task<IActionResult> DownloadFile(string type, string conversionId)
        {
            try
            {
                var filePath = GetFilePath(type, conversionId);
                
                if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
                {
                    _logger.LogWarning("ファイルが見つかりません: Type={Type}, ConversionId={ConversionId}", type, conversionId);
                    return NotFound(new
                    {
                        success = false,
                        error = new
                        {
                            code = "FILE_NOT_FOUND",
                            message = "指定されたファイルが見つかりません"
                        }
                    });
                }

                var fileBytes = await System.IO.File.ReadAllBytesAsync(filePath);
                var fileName = Path.GetFileName(filePath);
                var contentType = GetContentType(type, Path.GetExtension(filePath));

                _logger.LogInformation("ファイルダウンロード: {FileName}, サイズ: {FileSize}bytes", fileName, fileBytes.Length);

                return File(fileBytes, contentType, fileName);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "ファイルダウンロード中にエラーが発生: Type={Type}, ConversionId={ConversionId}", type, conversionId);
                return StatusCode(500, new
                {
                    success = false,
                    error = new
                    {
                        code = "DOWNLOAD_ERROR",
                        message = "ファイルのダウンロード中にエラーが発生しました"
                    }
                });
            }
        }

        /// <summary>
        /// ヘルスチェック
        /// </summary>
        /// <returns>サーバー状態</returns>
        [HttpGet("/health")]
        public IActionResult Health()
        {
            return Ok(new
            {
                status = "healthy",
                timestamp = DateTime.UtcNow,
                version = "1.0.0"
            });
        }

        private string? GetFilePath(string type, string conversionId)
        {
            var outputDirectory = Path.Combine(_storagePath, "output");
            
            if (!Directory.Exists(outputDirectory))
            {
                return null;
            }

            // ファイル名パターンを検索
            var pattern = type.ToLower() switch
            {
                "audio" => $"{conversionId}_output.*",
                "image" => $"{conversionId}_output.*",
                _ => null
            };

            if (pattern == null) return null;

            var files = Directory.GetFiles(outputDirectory, pattern);
            return files.FirstOrDefault();
        }

        private string GetContentType(string type, string extension)
        {
            return type.ToLower() switch
            {
                "audio" => extension.ToLower() switch
                {
                    ".wav" => "audio/wav",
                    ".mp3" => "audio/mpeg",
                    _ => "application/octet-stream"
                },
                "image" => extension.ToLower() switch
                {
                    ".png" => "image/png",
                    ".jpg" or ".jpeg" => "image/jpeg",
                    _ => "application/octet-stream"
                },
                _ => "application/octet-stream"
            };
        }
    }
}