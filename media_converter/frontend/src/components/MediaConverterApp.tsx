import React, { useState, useEffect } from 'react';
import { ConversionOptions, ConversionResult, FileType } from '../types';
import { convertFile, getFileType, getDefaultOptions, healthCheck } from '../services/apiClient';
import FileUploadSection from './FileUploadSection';
import ConversionOptionsComponent from './ConversionOptions';
import ResultSection from './ResultSection';
import ErrorDisplay from './ErrorDisplay';
import { 
  ArrowPathIcon, 
  CheckCircleIcon,
  ExclamationCircleIcon,
  ServerIcon
} from '@heroicons/react/24/outline';

const MediaConverterApp: React.FC = () => {
  // State管理
  const [selectedFile, setSelectedFile] = useState<File | null>(null);
  const [fileType, setFileType] = useState<FileType>('unknown');
  const [conversionOptions, setConversionOptions] = useState<ConversionOptions>({});
  const [isConverting, setIsConverting] = useState(false);
  const [conversionResult, setConversionResult] = useState<ConversionResult | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [serverStatus, setServerStatus] = useState<'checking' | 'online' | 'offline'>('checking');

  // サーバーヘルスチェック
  useEffect(() => {
    const checkServerHealth = async () => {
      try {
        console.log('ヘルスチェック実行中...');
        const isHealthy = await healthCheck();
        console.log('ヘルスチェック結果:', isHealthy);
        setServerStatus(isHealthy ? 'online' : 'offline');
      } catch (error) {
        console.error('ヘルスチェック例外:', error);
        setServerStatus('offline');
      }
    };

    checkServerHealth();
    // 30秒間隔でヘルスチェック
    const interval = setInterval(checkServerHealth, 30000);
    return () => clearInterval(interval);
  }, []);

  // ファイル選択時の処理
  useEffect(() => {
    if (selectedFile) {
      const type = getFileType(selectedFile);
      setFileType(type);
      setConversionOptions(getDefaultOptions(type));
      setConversionResult(null);
      setError(null);
    } else {
      setFileType('unknown');
      setConversionOptions({});
      setConversionResult(null);
    }
  }, [selectedFile]);

  // ファイル変換処理
  const handleConvert = async () => {
    if (!selectedFile) {
      setError('ファイルを選択してください');
      return;
    }

    if (serverStatus === 'offline') {
      setError('バックエンドサーバーがオフラインです。サーバーを起動してください。');
      return;
    }

    setIsConverting(true);
    setError(null);
    setConversionResult(null);

    try {
      const result = await convertFile(selectedFile, conversionOptions);
      setConversionResult(result);
      
      if (!result.success) {
        setError(result.error || '変換に失敗しました');
      }
    } catch (error) {
      console.error('変換エラー:', error);
      setError(error instanceof Error ? error.message : '変換処理でエラーが発生しました');
    } finally {
      setIsConverting(false);
    }
  };

  // エラーをクリア
  const clearError = () => {
    setError(null);
  };

  // 新しい変換を開始
  const startNewConversion = () => {
    setSelectedFile(null);
    setConversionResult(null);
    setError(null);
  };

  // 変換方向の判定
  const getConversionDirection = () => {
    if (fileType === 'image') return '画像 → 音声';
    if (fileType === 'audio') return '音声 → 画像';
    return '不明';
  };

  // サーバーステータス表示
  const renderServerStatus = () => {
    const statusConfig = {
      checking: { color: 'text-yellow-600', bg: 'bg-yellow-100', icon: ArrowPathIcon, text: '接続確認中...' },
      online: { color: 'text-green-600', bg: 'bg-green-100', icon: CheckCircleIcon, text: 'サーバーオンライン' },
      offline: { color: 'text-red-600', bg: 'bg-red-100', icon: ExclamationCircleIcon, text: 'サーバーオフライン' },
    };

    const config = statusConfig[serverStatus];
    const IconComponent = config.icon;

    return (
      <div className={`flex items-center space-x-2 px-3 py-2 rounded-full ${config.bg}`}>
        <ServerIcon className="h-4 w-4 text-gray-500" />
        <IconComponent className={`h-4 w-4 ${config.color} ${serverStatus === 'checking' ? 'animate-spin' : ''}`} />
        <span className={`text-sm font-medium ${config.color}`}>
          {config.text}
        </span>
      </div>
    );
  };

  return (
    <div className="min-h-screen bg-gray-50">
      {/* ヘッダー */}
      <header className="bg-white shadow-sm border-b border-gray-200">
        <div className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-6">
          <div className="flex items-center justify-between">
            <div>
              <h1 className="text-3xl font-bold text-gray-900">Media Converter</h1>
              <p className="mt-1 text-sm text-gray-600">
                音の三要素と色の三属性の科学的マッピングによるメディア変換システム
              </p>
            </div>
            {renderServerStatus()}
          </div>
        </div>
      </header>

      {/* メインコンテンツ */}
      <main className="max-w-7xl mx-auto px-4 sm:px-6 lg:px-8 py-8">
        <div className="space-y-8">
          {/* エラー表示 */}
          <ErrorDisplay 
            error={error} 
            onDismiss={clearError} 
          />

          {/* 変換ステップ表示 */}
          {selectedFile && (
            <div className="bg-blue-50 border border-blue-200 rounded-lg p-4">
              <div className="flex items-center space-x-2">
                <div className="w-3 h-3 bg-blue-500 rounded-full"></div>
                <span className="text-sm font-medium text-blue-800">
                  変換方向: {getConversionDirection()}
                </span>
              </div>
            </div>
          )}

          {/* ファイルアップロード */}
          <div className="bg-white rounded-lg shadow p-6">
            <FileUploadSection
              onFileSelect={setSelectedFile}
              selectedFile={selectedFile}
              disabled={isConverting}
            />
          </div>

          {/* 変換オプション */}
          {selectedFile && (
            <ConversionOptionsComponent
              selectedFile={selectedFile}
              options={conversionOptions}
              onChange={setConversionOptions}
              disabled={isConverting}
            />
          )}

          {/* 変換ボタン */}
          {selectedFile && !conversionResult && (
            <div className="flex flex-col items-center space-y-2">
              <button
                onClick={handleConvert}
                disabled={isConverting || serverStatus !== 'online'}
                className={`
                  flex items-center space-x-2 px-8 py-3 text-lg font-medium rounded-lg
                  ${isConverting || serverStatus !== 'online'
                    ? 'bg-gray-400 text-white cursor-not-allowed'
                    : 'bg-primary-600 text-white hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500'
                  }
                `}
              >
                {isConverting && (
                  <ArrowPathIcon className="h-5 w-5 animate-spin" />
                )}
                <span>
                  {isConverting ? '変換中...' : '変換を開始'}
                </span>
              </button>
              
              {/* デバッグ情報（一時的に強制表示） */}
              <div className="text-xs text-gray-700 bg-yellow-100 p-3 rounded border">
                <div><strong>デバッグ情報:</strong></div>
                <div>NODE_ENV: {process.env.NODE_ENV || 'undefined'}</div>
                <div>ファイル: {selectedFile?.name || '未選択'}</div>
                <div>ファイルタイプ: {selectedFile?.type || 'null'}</div>
                <div>サーバーステータス: {serverStatus}</div>
                <div>変換中: {isConverting.toString()}</div>
                <div>変換結果: {conversionResult ? 'あり' : 'なし'}</div>
                <div>ボタン無効化: {(isConverting || serverStatus !== 'online').toString()}</div>
              </div>
            </div>
          )}

          {/* 変換中の進行状況表示 */}
          {isConverting && (
            <div className="bg-white rounded-lg shadow p-6">
              <div className="text-center">
                <ArrowPathIcon className="h-12 w-12 animate-spin mx-auto text-primary-500 mb-4" />
                <h3 className="text-lg font-medium text-gray-900 mb-2">変換処理中</h3>
                <p className="text-sm text-gray-600">
                  {fileType === 'image' ? '画像を音声に変換しています...' : '音声を画像に変換しています...'}
                </p>
                <div className="mt-4 bg-gray-200 rounded-full h-2">
                  <div className="bg-primary-500 h-2 rounded-full animate-pulse-slow" style={{ width: '70%' }}></div>
                </div>
                <p className="text-xs text-gray-500 mt-2">
                  処理にはファイルサイズに応じて数秒から数分かかる場合があります
                </p>
              </div>
            </div>
          )}

          {/* 変換結果 */}
          {conversionResult && !isConverting && (
            <>
              <ResultSection 
                result={conversionResult}
                onDownload={() => console.log('ファイルダウンロード完了')}
              />
              
              <div className="flex justify-center">
                <button
                  onClick={startNewConversion}
                  className="px-6 py-2 text-sm font-medium text-primary-600 bg-primary-50 border border-primary-200 rounded-md hover:bg-primary-100 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500"
                >
                  新しいファイルを変換
                </button>
              </div>
            </>
          )}

          {/* フッター情報 */}
          <div className="text-center text-sm text-gray-500 border-t border-gray-200 pt-8 mt-12">
            <p>
              Media Converter - 音と色の科学的変換システム
            </p>
            <p className="mt-1">
              音の三要素（大きさ・音程・音色） ⟷ 色の三属性（彩度・明度・色相）
            </p>
          </div>
        </div>
      </main>
    </div>
  );
};

export default MediaConverterApp;