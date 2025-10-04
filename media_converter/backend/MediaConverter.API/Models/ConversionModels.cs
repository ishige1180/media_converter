namespace MediaConverter.API.Models
{
    /// <summary>
    /// 画像→音声変換リクエスト
    /// </summary>
    public class ImageToAudioRequest
    {
        public IFormFile ImageFile { get; set; } = null!;
        public double Duration { get; set; } = 10.0;
        public int SampleRate { get; set; } = 44100;
        public string OutputFormat { get; set; } = "wav";
    }

    /// <summary>
    /// 音声→画像変換リクエスト
    /// </summary>
    public class AudioToImageRequest
    {
        public IFormFile AudioFile { get; set; } = null!;
        public int Width { get; set; } = 500;
        public int Height { get; set; } = 500;
        public string OutputFormat { get; set; } = "png";
    }

    /// <summary>
    /// 変換レスポンス
    /// </summary>
    public class ConversionResponse
    {
        public bool Success { get; set; }
        public string ConversionId { get; set; } = string.Empty;
        public InputInfo InputInfo { get; set; } = new();
        public OutputInfo OutputInfo { get; set; } = new();
        public string DownloadUrl { get; set; } = string.Empty;
        public double ProcessingTime { get; set; }
        public ConversionSettings Settings { get; set; } = new();
        public ErrorInfo? Error { get; set; }
    }

    /// <summary>
    /// 入力ファイル情報
    /// </summary>
    public class InputInfo
    {
        public string FileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public string MimeType { get; set; } = string.Empty;
        public ImageInfo? ImageInfo { get; set; }
        public AudioInfo? AudioInfo { get; set; }
    }

    /// <summary>
    /// 出力ファイル情報
    /// </summary>
    public class OutputInfo
    {
        public string FileName { get; set; } = string.Empty;
        public long FileSize { get; set; }
        public ImageInfo? ImageInfo { get; set; }
        public AudioInfo? AudioInfo { get; set; }
    }

    /// <summary>
    /// 画像情報
    /// </summary>
    public class ImageInfo
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public ImageAnalysis? Analysis { get; set; }
    }

    /// <summary>
    /// 音声情報
    /// </summary>
    public class AudioInfo
    {
        public double Duration { get; set; }
        public int SampleRate { get; set; }
        public AudioAnalysis? Analysis { get; set; }
    }

    /// <summary>
    /// 画像分析情報
    /// </summary>
    public class ImageAnalysis
    {
        public double AverageHue { get; set; }
        public double AverageSaturation { get; set; }
        public double AverageBrightness { get; set; }
        public string[] DominantColors { get; set; } = Array.Empty<string>();
        public string Complexity { get; set; } = string.Empty;
        public double Symmetry { get; set; }
    }

    /// <summary>
    /// 音響分析情報
    /// </summary>
    public class AudioAnalysis
    {
        public double AverageVolume { get; set; }
        public double AverageFrequency { get; set; }
        public double MfccScore { get; set; }
        public string FrequencyRange { get; set; } = string.Empty;
        public double DynamicRange { get; set; }
    }

    /// <summary>
    /// 変換設定情報
    /// </summary>
    public class ConversionSettings
    {
        public string MappingType { get; set; } = "linear";
        public int SegmentCount { get; set; } = 25000;
        public string Style { get; set; } = "abstract";
    }

    /// <summary>
    /// エラー情報
    /// </summary>
    public class ErrorInfo
    {
        public string Code { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public Dictionary<string, object>? Details { get; set; }
    }
}