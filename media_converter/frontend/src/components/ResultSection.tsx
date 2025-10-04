import React, { useState } from 'react';
import { ConversionResult } from '../types';
import { downloadFile } from '../services/apiClient';
import { 
  ArrowDownTrayIcon, 
  PlayIcon, 
  PauseIcon,
  PhotoIcon,
  MusicalNoteIcon,
  InformationCircleIcon
} from '@heroicons/react/24/outline';

interface ResultSectionProps {
  result: ConversionResult | null;
  onDownload?: (result: ConversionResult) => void;
}

const ResultSection: React.FC<ResultSectionProps> = ({ result, onDownload }) => {
  const [isPlaying, setIsPlaying] = useState(false);
  const [audio, setAudio] = useState<HTMLAudioElement | null>(null);
  const [downloadLoading, setDownloadLoading] = useState(false);

  if (!result || !result.success) {
    return null;
  }

  const isAudioOutput = result.outputInfo.fileName.match(/\.(wav|mp3)$/i);
  const isImageOutput = result.outputInfo.fileName.match(/\.(png|jpeg|jpg)$/i);

  const handlePlayPause = () => {
    if (!isAudioOutput) return;

    if (!audio) {
      const newAudio = new Audio(result.downloadUrl);
      newAudio.onended = () => setIsPlaying(false);
      newAudio.onpause = () => setIsPlaying(false);
      newAudio.onplay = () => setIsPlaying(true);
      setAudio(newAudio);
      newAudio.play();
    } else {
      if (isPlaying) {
        audio.pause();
      } else {
        audio.play();
      }
    }
  };

  const handleDownload = async () => {
    try {
      setDownloadLoading(true);
      console.log('ダウンロード開始 - URL:', result.downloadUrl);
      await downloadFile(result.downloadUrl, result.outputInfo.fileName);
      if (onDownload) {
        onDownload(result);
      }
    } catch (error) {
      console.error('ダウンロードエラー:', error);
      let errorMessage = 'ダウンロードに失敗しました';
      if (error instanceof Error) {
        errorMessage = error.message;
      }
      alert(`ダウンロードエラー:\n${errorMessage}\n\nURL: ${result.downloadUrl}`);
    } finally {
      setDownloadLoading(false);
    }
  };

  const formatAnalysisValue = (value: number, unit: string = '') => {
    return `${value.toFixed(2)}${unit}`;
  };

  const renderImagePreview = () => (
    <div className="space-y-4">
      <div className="flex items-center space-x-2">
        <PhotoIcon className="h-5 w-5 text-green-500" />
        <h3 className="text-lg font-medium text-gray-900">生成された画像</h3>
      </div>
      
      <div className="bg-gray-50 border-2 border-dashed border-gray-200 rounded-lg p-4">
        <img
          src={result.downloadUrl}
          alt="変換結果"
          className="max-w-full h-auto rounded shadow-sm mx-auto"
          style={{ maxHeight: '400px' }}
        />
      </div>

      <div className="text-sm text-gray-600">
        <p>サイズ: {result.outputInfo.imageInfo?.width || result.outputInfo.imageSize?.width} × {result.outputInfo.imageInfo?.height || result.outputInfo.imageSize?.height} ピクセル</p>
        <p>ファイルサイズ: {(result.outputInfo.fileSize / 1024 / 1024).toFixed(2)} MB</p>
        <p>ファイル名: {result.outputInfo.fileName}</p>
        {result.inputInfo.audioInfo?.analysis && (
          <>
            <p className="text-blue-600">入力音声分析:</p>
            <p>・平均音量: {result.inputInfo.audioInfo.analysis.averageVolume} dB</p>
            <p>・平均周波数: {result.inputInfo.audioInfo.analysis.averageFrequency} Hz</p>
            <p>・MFCCスコア: {result.inputInfo.audioInfo.analysis.mfccScore}</p>
            <p>・周波数範囲: {result.inputInfo.audioInfo.analysis.frequencyRange}</p>
          </>
        )}
        
        {/* デバッグ情報（一時的に強制表示） */}
        <div className="mt-4 border-t pt-4">
          <p className="text-xs text-gray-500">NODE_ENV: {process.env.NODE_ENV || 'undefined'}</p>
          <p className="text-xs text-blue-600 mt-2">ダウンロードURL: {result.downloadUrl}</p>
          <p className="text-xs text-green-600">フルURL: {result.downloadUrl.startsWith('http') ? result.downloadUrl : window.location.origin + result.downloadUrl}</p>
          
          {/* 音声から画像の場合のカラーマッピング情報 */}
          {result.inputInfo.audioInfo && result.outputInfo.imageInfo && (
            <div className="mt-3 p-2 bg-red-50 border border-red-200 rounded">
              <p className="text-xs font-bold text-red-800">カラーマッピングデバッグ情報:</p>
              <p className="text-xs text-red-700">音量({result.inputInfo.audioInfo.analysis?.averageVolume}dB) → 彩度</p>
              <p className="text-xs text-red-700">周波数({result.inputInfo.audioInfo.analysis?.averageFrequency}Hz) → 明度</p>
              <p className="text-xs text-red-700">MFCC({result.inputInfo.audioInfo.analysis?.mfccScore}) → 色相</p>
              <p className="text-xs text-red-700 font-bold">⚠️ 全ての値が0である場合、真っ黒な画像が生成されます</p>
              <p className="text-xs text-red-700">入力ファイル: {result.inputInfo.fileName} ({result.inputInfo.mimeType})</p>
              <p className="text-xs text-red-700">出力ファイル: {result.outputInfo.fileName} ({(result.outputInfo.fileSize / 1024).toFixed(1)}KB)</p>
            </div>
          )}
          
          {/* 音声から画像の場合のエラー警告 */}
          {result.inputInfo.audioInfo && result.inputInfo.audioInfo.analysis === null && (
            <div className="mt-3 p-3 bg-red-100 border border-red-300 rounded">
              <p className="text-sm font-bold text-red-800">⚠️ 重大な問題が発生しました</p>
              <p className="text-sm text-red-700 mt-2">バックエンドで音響分析が失敗しています</p>
              <p className="text-xs text-red-600 mt-2">原因:</p>
              <ul className="text-xs text-red-600 ml-4 list-disc">
                <li>NWavesライブラリの問題</li>
                <li>音声ファイルの読み込み失敗</li>
                <li>MFCC計算のエラー</li>
                <li>AudioAnalyzer.csのAnalyzeAudioメソッドで例外発生</li>
              </ul>
              <p className="text-xs text-red-600 mt-2">結果: 音量=0, 周波数=0, MFCC=0 → 真っ黒な画像が生成</p>
            </div>
          )}
          
          {/* 音声から画像の場合のカラーマッピング情報 */}
          {result.inputInfo.audioInfo && (
            <div className="mt-3 p-2 bg-orange-50 border border-orange-200 rounded">
              <p className="text-xs font-bold text-orange-800">カラーマッピングデバッグ情報:</p>
              <p className="text-xs text-orange-700">音量({result.inputInfo.audioInfo.analysis?.averageVolume || '?'}dB) → 彩度</p>
              <p className="text-xs text-orange-700">周波数({result.inputInfo.audioInfo.analysis?.averageFrequency || '?'}Hz) → 明度</p>
              <p className="text-xs text-orange-700">MFCC({result.inputInfo.audioInfo.analysis?.mfccScore || '?'}) → 色相</p>
              <p className="text-xs text-orange-700">入力ファイル: {result.inputInfo.fileName} ({result.inputInfo.mimeType})</p>
              <p className="text-xs text-orange-700">出力ファイル: {result.outputInfo.fileName} ({(result.outputInfo.fileSize / 1024).toFixed(1)}KB)</p>
              <p className="text-xs text-orange-700 font-bold">結果: averageHue={result.outputInfo.imageInfo?.analysis?.averageHue}, averageBrightness={result.outputInfo.imageInfo?.analysis?.averageBrightness}</p>
            </div>
          )}
          
          <details className="text-xs text-gray-500 mt-2">
            <summary>変換結果詳細 (Debug)</summary>
            <pre className="mt-1 bg-gray-100 p-2 rounded text-xs overflow-auto">
              {JSON.stringify(result, null, 2)}
            </pre>
          </details>
        </div>
      </div>
    </div>
  );

  const renderAudioPlayer = () => (
    <div className="space-y-4">
      <div className="flex items-center space-x-2">
        <MusicalNoteIcon className="h-5 w-5 text-purple-500" />
        <h3 className="text-lg font-medium text-gray-900">生成された音声</h3>
      </div>
      
      <div className="bg-gray-50 border border-gray-200 rounded-lg p-6">
        <div className="flex items-center justify-center space-x-4">
          <button
            onClick={handlePlayPause}
            className="flex items-center justify-center w-16 h-16 bg-primary-600 text-white rounded-full hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500"
          >
            {isPlaying ? (
              <PauseIcon className="h-8 w-8" />
            ) : (
              <PlayIcon className="h-8 w-8 ml-1" />
            )}
          </button>
          
          <div className="flex-1">
            <audio
              controls
              className="w-full"
              src={result.downloadUrl}
              onPlay={() => setIsPlaying(true)}
              onPause={() => setIsPlaying(false)}
              onEnded={() => setIsPlaying(false)}
            />
          </div>
        </div>
      </div>

      <div className="text-sm text-gray-600">
        <p>再生時間: {result.outputInfo.audioInfo?.duration ? result.outputInfo.audioInfo.duration.toFixed(2) + '秒' : result.outputInfo.duration ? result.outputInfo.duration.toFixed(2) + '秒' : '不明'}</p>
        <p>サンプルレート: {result.outputInfo.audioInfo?.sampleRate ? result.outputInfo.audioInfo.sampleRate.toLocaleString() + ' Hz' : result.outputInfo.sampleRate ? result.outputInfo.sampleRate.toLocaleString() + ' Hz' : '不明'}</p>
        <p>ファイルサイズ: {(result.outputInfo.fileSize / 1024 / 1024).toFixed(2)} MB</p>
        <p>ファイル名: {result.outputInfo.fileName}</p>
        {result.outputInfo.audioInfo?.analysis && (
          <>
            <p>平均音量: {result.outputInfo.audioInfo.analysis.averageVolume} dB</p>
            <p>周波数範囲: {result.outputInfo.audioInfo.analysis.frequencyRange}</p>
            <p>ダイナミックレンジ: {result.outputInfo.audioInfo.analysis.dynamicRange} dB</p>
          </>
        )}
        <p className="text-green-600 mt-2">処理時間: {result.processingTime?.toFixed(2)}s</p>
        {/* デバッグ情報（一時的に強制表示） */}
        <div className="mt-4 border-t pt-4">
          <p className="text-xs text-gray-500">NODE_ENV: {process.env.NODE_ENV || 'undefined'}</p>
          <p className="text-xs text-blue-600 mt-2">ダウンロードURL: {result.downloadUrl}</p>
          <p className="text-xs text-green-600">フルURL: {result.downloadUrl.startsWith('http') ? result.downloadUrl : window.location.origin + result.downloadUrl}</p>
          
          {/* 音声から画像の場合のカラーマッピング情報 */}
          {result.inputInfo.audioInfo && result.outputInfo.imageInfo && (
            <div className="mt-3 p-2 bg-red-50 border border-red-200 rounded">
              <p className="text-xs font-bold text-red-800">カラーマッピングデバッグ情報:</p>
              <p className="text-xs text-red-700">音量({result.inputInfo.audioInfo.analysis?.averageVolume}dB) → 彩度</p>
              <p className="text-xs text-red-700">周波数({result.inputInfo.audioInfo.analysis?.averageFrequency}Hz) → 明度</p>
              <p className="text-xs text-red-700">MFCC({result.inputInfo.audioInfo.analysis?.mfccScore}) → 色相</p>
              <p className="text-xs text-red-700 font-bold">⚠️ 全ての値が0である場合、真っ黒な画像が生成されます</p>
              <p className="text-xs text-red-700">入力ファイル: {result.inputInfo.fileName} ({result.inputInfo.mimeType})</p>
              <p className="text-xs text-red-700">出力ファイル: {result.outputInfo.fileName} ({(result.outputInfo.fileSize / 1024).toFixed(1)}KB)</p>
            </div>
          )}
          
          <details className="text-xs text-gray-500 mt-2">
            <summary>変換結果詳細 (Debug)</summary>
            <pre className="mt-1 bg-gray-100 p-2 rounded text-xs overflow-auto">
              {JSON.stringify(result, null, 2)}
            </pre>
          </details>
        </div>
      </div>
    </div>
  );

  const renderAnalysisInfo = () => (
    <div className="bg-gray-50 border border-gray-200 rounded-lg p-4">
      <div className="flex items-center space-x-2 mb-3">
        <InformationCircleIcon className="h-5 w-5 text-blue-500" />
        <h4 className="font-medium text-gray-900">変換分析情報</h4>
      </div>
      
      <div className="grid grid-cols-1 md:grid-cols-2 gap-4 text-sm">
        <div>
          <h5 className="font-medium text-gray-700 mb-2">入力ファイル</h5>
          <ul className="space-y-1 text-gray-600">
            <li>ファイル名: {result.inputInfo.fileName}</li>
            {result.inputInfo.duration && (
              <li>再生時間: {result.inputInfo.duration.toFixed(2)}秒</li>
            )}
            {result.inputInfo.imageSize && (
              <li>画像サイズ: {result.inputInfo.imageSize.width} × {result.inputInfo.imageSize.height}px</li>
            )}
            {result.inputInfo.audioAnalysis && (
              <>
                <li>平均音量: {formatAnalysisValue(result.inputInfo.audioAnalysis.averageVolume, ' dB')}</li>
                <li>音色複雑度: {formatAnalysisValue(result.inputInfo.audioAnalysis.mfccScore)}</li>
                {result.inputInfo.audioAnalysis.averageFrequency && (
                  <li>平均周波数: {formatAnalysisValue(result.inputInfo.audioAnalysis.averageFrequency, ' Hz')}</li>
                )}
              </>
            )}
            {result.inputInfo.colorAnalysis && (
              <>
                <li>平均色相: {formatAnalysisValue(result.inputInfo.colorAnalysis.averageHue, '°')}</li>
                <li>平均彩度: {formatAnalysisValue(result.inputInfo.colorAnalysis.averageSaturation, '%')}</li>
                <li>平均明度: {formatAnalysisValue(result.inputInfo.colorAnalysis.averageBrightness, '%')}</li>
              </>
            )}
          </ul>
        </div>
        
        <div>
          <h5 className="font-medium text-gray-700 mb-2">出力ファイル</h5>
          <ul className="space-y-1 text-gray-600">
            <li>ファイル名: {result.outputInfo.fileName}</li>
            {result.outputInfo.duration && (
              <li>再生時間: {result.outputInfo.duration.toFixed(2)}秒</li>
            )}
            {result.outputInfo.imageSize && (
              <li>画像サイズ: {result.outputInfo.imageSize.width} × {result.outputInfo.imageSize.height}px</li>
            )}
            {result.outputInfo.audioAnalysis && (
              <>
                <li>平均音量: {formatAnalysisValue(result.outputInfo.audioAnalysis.averageVolume, ' dB')}</li>
                <li>音色複雑度: {formatAnalysisValue(result.outputInfo.audioAnalysis.mfccScore)}</li>
                {result.outputInfo.audioAnalysis.averageFrequency && (
                  <li>平均周波数: {formatAnalysisValue(result.outputInfo.audioAnalysis.averageFrequency, ' Hz')}</li>
                )}
              </>
            )}
            {result.outputInfo.colorAnalysis && (
              <>
                <li>平均色相: {formatAnalysisValue(result.outputInfo.colorAnalysis.averageHue, '°')}</li>
                <li>平均彩度: {formatAnalysisValue(result.outputInfo.colorAnalysis.averageSaturation, '%')}</li>
                <li>平均明度: {formatAnalysisValue(result.outputInfo.colorAnalysis.averageBrightness, '%')}</li>
                {result.outputInfo.colorAnalysis.dominantColors && (
                  <li>
                    主要色: 
                    <div className="flex space-x-1 mt-1">
                      {result.outputInfo.colorAnalysis.dominantColors.slice(0, 5).map((color, index) => (
                        <div
                          key={index}
                          className="w-4 h-4 border border-gray-300 rounded"
                          style={{ backgroundColor: color }}
                          title={color}
                        />
                      ))}
                    </div>
                  </li>
                )}
              </>
            )}
          </ul>
        </div>
      </div>
    </div>
  );

  return (
    <div className="space-y-6">
      <div className="flex items-center justify-between">
        <h2 className="text-xl font-semibold text-gray-900">変換結果</h2>
        <button
          onClick={handleDownload}
          disabled={downloadLoading}
          className={`
            flex items-center space-x-2 px-4 py-2 text-sm font-medium rounded-md
            ${downloadLoading
              ? 'bg-gray-400 text-white cursor-not-allowed'
              : 'bg-primary-600 text-white hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500'
            }
          `}
        >
          <ArrowDownTrayIcon className="h-4 w-4" />
          <span>{downloadLoading ? 'ダウンロード中...' : 'ダウンロード'}</span>
        </button>
      </div>

      <div className="bg-white border border-gray-200 rounded-lg p-6">
        {isImageOutput && renderImagePreview()}
        {isAudioOutput && renderAudioPlayer()}
      </div>

      {renderAnalysisInfo()}

      <div className="text-xs text-gray-500 bg-yellow-50 border border-yellow-200 rounded p-3">
        💡 <strong>科学的変換について:</strong> この変換は音の三要素（大きさ・音程・音色）と色の三属性（彩度・明度・色相）の科学的マッピングに基づいて行われています。
      </div>
    </div>
  );
};

export default ResultSection;