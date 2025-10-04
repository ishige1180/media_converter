import React from 'react';
import { XCircleIcon, ExclamationTriangleIcon, XMarkIcon } from '@heroicons/react/24/outline';

interface ErrorDisplayProps {
  error: string | null;
  onDismiss?: () => void;
  type?: 'error' | 'warning' | 'info';
}

const ErrorDisplay: React.FC<ErrorDisplayProps> = ({ 
  error, 
  onDismiss, 
  type = 'error' 
}) => {
  if (!error) {
    return null;
  }

  const getErrorConfig = () => {
    switch (type) {
      case 'warning':
        return {
          bgColor: 'bg-yellow-50',
          borderColor: 'border-yellow-200',
          textColor: 'text-yellow-800',
          iconColor: 'text-yellow-500',
          icon: ExclamationTriangleIcon,
        };
      case 'info':
        return {
          bgColor: 'bg-blue-50',
          borderColor: 'border-blue-200',
          textColor: 'text-blue-800',
          iconColor: 'text-blue-500',
          icon: ExclamationTriangleIcon,
        };
      case 'error':
      default:
        return {
          bgColor: 'bg-red-50',
          borderColor: 'border-red-200',
          textColor: 'text-red-800',
          iconColor: 'text-red-500',
          icon: XCircleIcon,
        };
    }
  };

  const config = getErrorConfig();
  const IconComponent = config.icon;

  // エラーメッセージをユーザーフレンドリーに変換
  const getFriendlyMessage = (errorMessage: string): string => {
    const lowerError = errorMessage.toLowerCase();
    
    if (lowerError.includes('network') || lowerError.includes('fetch')) {
      return 'ネットワーク接続に問題があります。インターネット接続を確認してください。';
    }
    
    if (lowerError.includes('timeout')) {
      return '処理に時間がかかりすぎています。もう一度お試しください。';
    }
    
    if (lowerError.includes('file size') || lowerError.includes('too large')) {
      return 'ファイルサイズが大きすぎます。100MB以下のファイルをご使用ください。';
    }
    
    if (lowerError.includes('unsupported') || lowerError.includes('format')) {
      return 'サポートされていないファイル形式です。WAV、MP3、PNG、JPEG ファイルをご使用ください。';
    }
    
    if (lowerError.includes('server') || lowerError.includes('500')) {
      return 'サーバーで問題が発生しました。しばらく待ってからもう一度お試しください。';
    }
    
    if (lowerError.includes('conversion') || lowerError.includes('変換')) {
      return 'ファイルの変換処理でエラーが発生しました。ファイルの形式や内容を確認してください。';
    }

    if (lowerError.includes('cors')) {
      return 'バックエンドサーバーへの接続に問題があります。サーバーが起動していることを確認してください。';
    }
    
    // デフォルトメッセージ
    return errorMessage || '予期しないエラーが発生しました。';
  };

  const getSuggestions = (errorMessage: string): string[] => {
    const lowerError = errorMessage.toLowerCase();
    const suggestions: string[] = [];
    
    if (lowerError.includes('network') || lowerError.includes('cors')) {
      suggestions.push('バックエンドサーバー（localhost:5245）が起動していることを確認してください');
      suggestions.push('ファイアウォールやセキュリティソフトがアクセスをブロックしていないか確認してください');
    }
    
    if (lowerError.includes('file') || lowerError.includes('format')) {
      suggestions.push('対応形式: 音声（WAV、MP3）、画像（PNG、JPEG）');
      suggestions.push('ファイルサイズ: 100MB以下');
      suggestions.push('音声時間: 1000秒（16分40秒）まで');
      suggestions.push('ファイルが破損していないか確認してください');
    }
    
    if (lowerError.includes('timeout') || lowerError.includes('server')) {
      suggestions.push('しばらく時間をおいて再試行してください');
      suggestions.push('より小さなファイルで試してみてください');
    }
    
    if (suggestions.length === 0) {
      suggestions.push('ページを再読み込みして再試行してください');
      suggestions.push('問題が続く場合は、開発者にお問い合わせください');
    }
    
    return suggestions;
  };

  const friendlyMessage = getFriendlyMessage(error);
  const suggestions = getSuggestions(error);

  return (
    <div className={`${config.bgColor} ${config.borderColor} border rounded-lg p-4 mb-4`}>
      <div className="flex items-start">
        <div className="flex-shrink-0">
          <IconComponent className={`h-5 w-5 ${config.iconColor}`} />
        </div>
        
        <div className="ml-3 flex-1">
          <div className="flex items-center justify-between">
            <h3 className={`text-sm font-medium ${config.textColor}`}>
              {type === 'warning' ? '警告' : type === 'info' ? '情報' : 'エラーが発生しました'}
            </h3>
            
            {onDismiss && (
              <button
                onClick={onDismiss}
                className={`${config.iconColor} hover:opacity-75 focus:outline-none`}
              >
                <XMarkIcon className="h-4 w-4" />
              </button>
            )}
          </div>
          
          <div className={`mt-2 text-sm ${config.textColor}`}>
            <p>{friendlyMessage}</p>
            
            {suggestions.length > 0 && (
              <div className="mt-3">
                <p className="font-medium">解決方法:</p>
                <ul className="mt-1 space-y-1">
                  {suggestions.map((suggestion, index) => (
                    <li key={index} className="flex items-start">
                      <span className="mr-2">•</span>
                      <span>{suggestion}</span>
                    </li>
                  ))}
                </ul>
              </div>
            )}
            
            {process.env.NODE_ENV === 'development' && (
              <details className="mt-4">
                <summary className={`cursor-pointer text-xs ${config.textColor} opacity-75`}>
                  技術的な詳細（開発者向け）
                </summary>
                <pre className={`mt-2 text-xs ${config.textColor} opacity-75 whitespace-pre-wrap break-all`}>
                  {error}
                </pre>
              </details>
            )}
          </div>
        </div>
      </div>
    </div>
  );
};

export default ErrorDisplay;