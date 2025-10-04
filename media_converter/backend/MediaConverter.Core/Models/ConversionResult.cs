using System;

namespace MediaConverter.Core.Models
{
    /// <summary>
    /// 変換方向を示す列挙型
    /// </summary>
    public enum ConversionDirection
    {
        AudioToImage,
        ImageToAudio
    }

    /// <summary>
    /// 可逆変換対応の変換結果
    /// </summary>
    public class ConversionResult
    {
        public byte[] ConvertedData { get; set; } = Array.Empty<byte>();
        public string OutputFileName { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public DateTime ProcessedAt { get; set; }
        public ConversionDirection Direction { get; set; }
        
        /// <summary>
        /// 逆変換用メタデータ（JSON形式）
        /// </summary>
        public string? ConversionMetadata { get; set; }
        
        /// <summary>
        /// 変換プロセス固有のID
        /// </summary>
        public string ConversionId { get; set; } = string.Empty;
        
        /// <summary>
        /// 元ファイルの情報（可逆変換のため）
        /// </summary>
        public OriginalFileInfo? OriginalFile { get; set; }
    }

    /// <summary>
    /// 元ファイル情報
    /// </summary>
    public class OriginalFileInfo
    {
        public string FileName { get; set; } = string.Empty;
        public string MimeType { get; set; } = string.Empty;
        public long FileSizeBytes { get; set; }
        public DateTime UploadedAt { get; set; }
        
        /// <summary>
        /// 音声ファイル固有の情報
        /// </summary>
        public AudioFileInfo? AudioInfo { get; set; }
        
        /// <summary>
        /// 画像ファイル固有の情報
        /// </summary>
        public ImageFileInfo? ImageInfo { get; set; }
    }

    /// <summary>
    /// 音声ファイル情報
    /// </summary>
    public class AudioFileInfo
    {
        public double DurationSeconds { get; set; }
        public int SampleRate { get; set; }
        public int Channels { get; set; }
        public int BitRate { get; set; }
    }

    /// <summary>
    /// 画像ファイル情報
    /// </summary>
    public class ImageFileInfo
    {
        public int Width { get; set; }
        public int Height { get; set; }
        public int ColorDepth { get; set; }
        public string Format { get; set; } = string.Empty;
    }
}