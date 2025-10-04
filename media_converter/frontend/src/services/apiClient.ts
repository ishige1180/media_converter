import axios, { AxiosResponse } from 'axios';
import { ConversionResult, ConversionOptions, FileType } from '../types';

// APIクライアント設定
// 開発環境ではpackage.jsonのproxy設定を使用
const API_BASE_URL = process.env.NODE_ENV === 'development' ? '' : 'http://localhost:5245';

const apiClient = axios.create({
  baseURL: API_BASE_URL,
  timeout: 300000, // 5分タイムアウト
  headers: {
    'Accept': 'application/json',
  },
});

// ファイルタイプ判定ユーティリティ
export const getFileType = (file: File): FileType => {
  if (file.type.startsWith('audio/')) return 'audio';
  if (file.type.startsWith('image/')) return 'image';
  return 'unknown';
};

// 変換方向の決定
export const getConversionDirection = (fileType: FileType) => {
  return fileType === 'audio' ? 'audio-to-image' : 'image-to-audio';
};

// 画像→音声変換API
export const convertImageToAudio = async (
  file: File,
  options: ConversionOptions
): Promise<ConversionResult> => {
  const formData = new FormData();
  formData.append('imageFile', file);
  
  // オプションの追加
  if (options.duration) {
    formData.append('duration', options.duration.toString());
  }
  if (options.sampleRate) {
    formData.append('sampleRate', options.sampleRate.toString());
  }
  if (options.outputFormat && (options.outputFormat === 'wav' || options.outputFormat === 'mp3')) {
    formData.append('outputFormat', options.outputFormat);
  }

  try {
    const response: AxiosResponse<ConversionResult> = await apiClient.post(
      '/api/convert/image-to-audio',
      formData,
      {
        headers: {
          'Content-Type': 'multipart/form-data',
        },
      }
    );

    return response.data;
  } catch (error) {
    console.error('画像→音声変換エラー:', error);
    throw new Error('画像→音声変換に失敗しました');
  }
};

// 音声→画像変換API
export const convertAudioToImage = async (
  file: File,
  options: ConversionOptions
): Promise<ConversionResult> => {
  const formData = new FormData();
  formData.append('audioFile', file);
  
  // オプションの追加
  if (options.imageSize) {
    formData.append('imageSize', JSON.stringify(options.imageSize));
  }
  if (options.outputFormat && (options.outputFormat === 'png' || options.outputFormat === 'jpeg')) {
    formData.append('outputFormat', options.outputFormat);
  }

  try {
    const response: AxiosResponse<ConversionResult> = await apiClient.post(
      '/api/convert/audio-to-image',
      formData,
      {
        headers: {
          'Content-Type': 'multipart/form-data',
        },
      }
    );

    return response.data;
  } catch (error) {
    console.error('音声→画像変換エラー:', error);
    throw new Error('音声→画像変換に失敗しました');
  }
};

// ファイル変換の統一インターface
export const convertFile = async (
  file: File,
  options: ConversionOptions
): Promise<ConversionResult> => {
  const fileType = getFileType(file);
  
  if (fileType === 'audio') {
    return convertAudioToImage(file, options);
  } else if (fileType === 'image') {
    return convertImageToAudio(file, options);
  } else {
    throw new Error('サポートされていないファイル形式です');
  }
};

// ファイルダウンロード
export const downloadFile = async (downloadUrl: string, fileName: string): Promise<void> => {
  try {
    console.log('ダウンロード開始:', downloadUrl, 'ファイル名:', fileName);
    
    const response = await apiClient.get(downloadUrl, {
      responseType: 'blob',
    });
    
    console.log('ダウンロードレスポンス:', {
      status: response.status,
      contentType: response.headers['content-type'],
      contentLength: response.headers['content-length'],
      blobSize: response.data.size,
      blobType: response.data.type
    });
    
    // HTMLがダウンロードされていないかチェック
    if (response.data.type === 'text/html' || response.headers['content-type']?.includes('text/html')) {
      throw new Error('HTMLファイルが返されました。ダウンロードURLが無効の可能性があります。');
    }

    const url = window.URL.createObjectURL(new Blob([response.data]));
    const link = document.createElement('a');
    link.href = url;
    link.setAttribute('download', fileName);
    link.style.display = 'none';
    document.body.appendChild(link);
    link.click();
    document.body.removeChild(link);
    window.URL.revokeObjectURL(url);
    
    console.log('ダウンロード完了:', fileName);
  } catch (error) {
    console.error('ファイルダウンロードエラー:', error);
    if (error instanceof Error) {
      throw error;
    }
    throw new Error('ファイルのダウンロードに失敗しました');
  }
};

// ヘルスチェック
export const healthCheck = async (): Promise<boolean> => {
  try {
    const url = API_BASE_URL ? API_BASE_URL + '/health' : '/health';
    console.log('ヘルスチェック開始: ', url);
    const response = await apiClient.get('/health');
    console.log('ヘルスチェック成功:', response.data);
    return true;
  } catch (error) {
    console.error('ヘルスチェックエラー:', error);
    if (error instanceof Error) {
      console.error('エラーメッセージ:', error.message);
    }
    return false;
  }
};

// デフォルトの変換オプション
export const getDefaultOptions = (fileType: FileType): ConversionOptions => {
  if (fileType === 'image') {
    // 画像→音声の場合
    return {
      duration: 60.0, // デフォルトは60秒（最大1000秒まで設定可能）
      sampleRate: 44100,
      outputFormat: 'wav',
    };
  } else {
    // 音声→画像の場合
    return {
      imageSize: { width: 500, height: 500 },
      outputFormat: 'png',
    };
  }
};

// サポートされているファイル形式の確認
export const isSupportedFileType = (file: File): boolean => {
  const supportedAudioTypes = ['audio/wav', 'audio/mp3', 'audio/mpeg'];
  const supportedImageTypes = ['image/png', 'image/jpeg', 'image/jpg'];
  
  return supportedAudioTypes.includes(file.type) || supportedImageTypes.includes(file.type);
};

// ファイルサイズの確認（100MB制限）
export const isValidFileSize = (file: File): boolean => {
  const maxSizeInBytes = 100 * 1024 * 1024; // 100MB
  return file.size <= maxSizeInBytes;
};

export default apiClient;