namespace MediaConverter.Core.Models
{
    /// <summary>
    /// 音響特徴量を表すクラス
    /// 音の三要素（音量、音程、音色）を0-100の範囲で正規化して保持
    /// </summary>
    public class AudioFeatures
    {
        /// <summary>
        /// 音の大きさ（0-100, -60dB〜0dBから正規化）
        /// </summary>
        public double Volume { get; set; }

        /// <summary>
        /// 音程（0-100, 80Hz〜8000Hzから対数スケールで正規化）
        /// </summary>
        public double Pitch { get; set; }

        /// <summary>
        /// 音色（0-100, MFCC絶対値平均0-30から正規化）
        /// </summary>
        public double Timbre { get; set; }

        /// <summary>
        /// セグメント開始時間（秒）
        /// </summary>
        public double StartTime { get; set; }

        /// <summary>
        /// セグメント終了時間（秒）
        /// </summary>
        public double EndTime { get; set; }
    }
}
