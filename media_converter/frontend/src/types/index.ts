// 変換オプションの型定義
export interface ConversionOptions {
  // 画像変換用オプション
  imageSize?: { 
    width: number; 
    height: number 
  };
  // 音声変換用オプション
  duration?: number; // 1.0-300.0秒
  sampleRate?: number; // 22050,44100,48000
  outputFormat?: 'wav' | 'mp3' | 'png' | 'jpeg';
}

// 音響特徴量の型定義
export interface AudioFeatures {
  volume: number;  // 音の大きさ (0-100)
  pitch: number;   // 音程 (0-100) 
  timbre: number;  // 音色 (0-100)
}

// 色データの型定義
export interface ColorData {
  hue: number;        // 色相 (0-360°)
  saturation: number; // 彩度 (0-100%)
  value: number;      // 明度 (0-100%)
}

// 音響分析結果の型定義
export interface AudioAnalysis {
  averageVolume: number;     // 平均音量 (dB)
  averageFrequency?: number; // 平均周波数 (Hz)
  frequencyRange?: string;   // 周波数範囲
  mfccScore: number;         // 音色複雑度
}

// 色分析結果の型定義
export interface ColorAnalysis {
  averageHue: number;        // 平均色相 (0-360°)
  averageSaturation: number; // 平均彩度 (0-100%)
  averageBrightness: number; // 平均明度 (0-100%)
  dominantColors?: string[]; // 主要色 (HEX形式)
}

// 入力情報の型定義（実際のAPIレスポンスに合わせて修正）
export interface InputInfo {
  fileName: string;
  fileSize: number;
  mimeType: string;
  imageInfo: ImageInfo | null;
  audioInfo: AudioInfo | null;
  // 後方互換性のため残しておく
  imageSize?: { width: number; height: number };
  colorAnalysis?: ColorAnalysis;
  duration?: number;
  sampleRate?: number;
  audioAnalysis?: AudioAnalysis;
}

// API から返される実際の構造に合わせた型定義
export interface AudioInfo {
  duration: number;
  sampleRate: number;
  analysis: {
    averageVolume: number;
    averageFrequency: number;
    mfccScore: number;
    frequencyRange: string;
    dynamicRange: number;
  };
}

export interface ImageInfo {
  width: number;
  height: number;
  analysis: any;
}

// 出力情報の型定義（実際のAPIレスポンスに合わせて修正）
export interface OutputInfo {
  fileName: string;
  fileSize: number;
  imageInfo: ImageInfo | null;
  audioInfo: AudioInfo | null;
  // 後方互換性のため残しておく
  duration?: number;
  sampleRate?: number;
  audioAnalysis?: AudioAnalysis;
  imageSize?: { width: number; height: number };
  colorAnalysis?: ColorAnalysis;
}

// 変換結果の型定義（実際のAPIレスポンスに合わせて修正）
export interface ConversionResult {
  success: boolean;
  conversionId: string;
  inputInfo: InputInfo;
  outputInfo: OutputInfo;
  downloadUrl: string;
  processingTime: number;
  settings: {
    mappingType: string;
    segmentCount: number;
    style: string;
  };
  error?: string;
}

// APIエラーレスポンスの型定義
export interface ApiError {
  success: false;
  error: string;
  details?: string;
}

// ファイルタイプの型定義
export type FileType = 'audio' | 'image' | 'unknown';

// 変換方向の型定義
export type ConversionDirection = 'image-to-audio' | 'audio-to-image';

// UIの状態管理用の型定義
export interface AppState {
  selectedFile: File | null;
  fileType: FileType;
  conversionOptions: ConversionOptions;
  isConverting: boolean;
  conversionResult: ConversionResult | null;
  error: string | null;
}

// プレビュー情報の型定義
export interface FilePreviewInfo {
  name: string;
  size: number;
  type: string;
  preview?: string; // 画像プレビュー用のData URL
}

// スライダーコンポーネントのProps型定義
export interface SliderProps {
  label: string;
  value: number;
  min: number;
  max: number;
  step: number;
  unit?: string;
  onChange: (value: number) => void;
  disabled?: boolean;
}

// セレクトコンポーネントのProps型定義
export interface SelectProps {
  label: string;
  value: string;
  options: { value: string; label: string }[];
  onChange: (value: string) => void;
  disabled?: boolean;
}