namespace MediaConverter.Core.Models
{
    /// <summary>
    /// 色データを表すクラス
    /// HSV色空間で色の三属性（色相、彩度、明度）を保持
    /// </summary>
    public class ColorData
    {
        /// <summary>
        /// 色相（0-360°）
        /// </summary>
        public double Hue { get; set; }

        /// <summary>
        /// 彩度（0-100%）
        /// </summary>
        public double Saturation { get; set; }

        /// <summary>
        /// 明度（0-100%）
        /// </summary>
        public double Value { get; set; }

        /// <summary>
        /// ピクセル位置X
        /// </summary>
        public int X { get; set; }

        /// <summary>
        /// ピクセル位置Y
        /// </summary>
        public int Y { get; set; }
    }
}