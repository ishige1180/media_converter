import React, { useCallback } from 'react';
import { useDropzone } from 'react-dropzone';
import { CloudArrowUpIcon, DocumentIcon, MusicalNoteIcon, PhotoIcon } from '@heroicons/react/24/outline';
import { FileType } from '../types';
import { getFileType, isSupportedFileType, isValidFileSize } from '../services/apiClient';

interface FileUploadSectionProps {
  onFileSelect: (file: File | null) => void;
  selectedFile: File | null;
  disabled?: boolean;
}

const FileUploadSection: React.FC<FileUploadSectionProps> = ({
  onFileSelect,
  selectedFile,
  disabled = false
}) => {
  const onDrop = useCallback(
    (acceptedFiles: File[], rejectedFiles: any[]) => {
      if (rejectedFiles.length > 0) {
        console.warn('拒否されたファイル:', rejectedFiles);
        return;
      }

      if (acceptedFiles.length > 0) {
        const file = acceptedFiles[0];
        
        // ファイル形式チェック
        if (!isSupportedFileType(file)) {
          alert('サポートされていないファイル形式です。音声ファイル（WAV, MP3）または画像ファイル（PNG, JPEG）を選択してください。');
          return;
        }

        // ファイルサイズチェック
        if (!isValidFileSize(file)) {
          alert('ファイルサイズが大きすぎます。10MB以下のファイルを選択してください。');
          return;
        }

        onFileSelect(file);
      }
    },
    [onFileSelect]
  );

  const { getRootProps, getInputProps, isDragActive } = useDropzone({
    onDrop,
    accept: {
      'audio/*': ['.wav', '.mp3'],
      'image/*': ['.png', '.jpg', '.jpeg']
    },
    multiple: false,
    disabled
  });

  const formatFileSize = (bytes: number): string => {
    if (bytes === 0) return '0 Bytes';
    const k = 1024;
    const sizes = ['Bytes', 'KB', 'MB', 'GB'];
    const i = Math.floor(Math.log(bytes) / Math.log(k));
    return parseFloat((bytes / Math.pow(k, i)).toFixed(2)) + ' ' + sizes[i];
  };

  const getFileIcon = (fileType: FileType) => {
    switch (fileType) {
      case 'audio':
        return <MusicalNoteIcon className="h-8 w-8 text-purple-500" />;
      case 'image':
        return <PhotoIcon className="h-8 w-8 text-green-500" />;
      default:
        return <DocumentIcon className="h-8 w-8 text-gray-500" />;
    }
  };

  const clearFile = () => {
    onFileSelect(null);
  };

  return (
    <div className="w-full">
      <div className="mb-4">
        <h2 className="text-lg font-semibold text-gray-900 mb-2">
          ファイルをアップロード
        </h2>
        <p className="text-sm text-gray-600">
          音声ファイル（WAV, MP3）または画像ファイル（PNG, JPEG）をアップロードしてください
        </p>
      </div>

      {!selectedFile ? (
        <div
          {...getRootProps()}
          className={`
            border-2 border-dashed rounded-lg p-8 text-center cursor-pointer transition-all duration-200
            ${
              isDragActive
                ? 'border-primary-500 bg-primary-50'
                : disabled
                ? 'border-gray-200 bg-gray-50 cursor-not-allowed'
                : 'border-gray-300 hover:border-primary-400 hover:bg-gray-50'
            }
          `}
        >
          <input {...getInputProps()} />
          <CloudArrowUpIcon className={`h-12 w-12 mx-auto mb-4 ${
            disabled ? 'text-gray-300' : 'text-gray-400'
          }`} />
          
          {isDragActive ? (
            <p className="text-primary-600 font-medium">
              ここにファイルをドロップしてください...
            </p>
          ) : (
            <div>
              <p className={`text-lg font-medium mb-2 ${
                disabled ? 'text-gray-400' : 'text-gray-700'
              }`}>
                ファイルをドラッグ&ドロップ
              </p>
              <p className={`text-sm mb-4 ${
                disabled ? 'text-gray-300' : 'text-gray-500'
              }`}>
                または
              </p>
              <button
                type="button"
                disabled={disabled}
                className={`
                  px-4 py-2 text-sm font-medium rounded-md border border-transparent
                  ${disabled
                    ? 'bg-gray-200 text-gray-400 cursor-not-allowed'
                    : 'bg-primary-600 text-white hover:bg-primary-700 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500'
                  }
                `}
              >
                ファイルを選択
              </button>
            </div>
          )}
          
          <p className={`text-xs mt-4 ${
            disabled ? 'text-gray-300' : 'text-gray-400'
          }`}>
            対応ファイル: WAV, MP3, PNG, JPEG（最大10MB）
          </p>
        </div>
      ) : (
        <div className="border border-gray-300 rounded-lg p-4 bg-white">
          <div className="flex items-center justify-between">
            <div className="flex items-center space-x-3">
              {getFileIcon(getFileType(selectedFile))}
              <div>
                <p className="font-medium text-gray-900 truncate max-w-xs">
                  {selectedFile.name}
                </p>
                <p className="text-sm text-gray-500">
                  {formatFileSize(selectedFile.size)} • {selectedFile.type}
                </p>
              </div>
            </div>
            <button
              onClick={clearFile}
              disabled={disabled}
              className={`
                px-3 py-1 text-sm font-medium rounded border
                ${disabled
                  ? 'border-gray-200 text-gray-400 cursor-not-allowed'
                  : 'border-gray-300 text-gray-700 hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500'
                }
              `}
            >
              削除
            </button>
          </div>
          
          {selectedFile.type.startsWith('image/') && (
            <div className="mt-3">
              <img
                src={URL.createObjectURL(selectedFile)}
                alt="プレビュー"
                className="max-h-32 rounded border border-gray-200"
                onLoad={(e) => URL.revokeObjectURL((e.target as HTMLImageElement).src)}
              />
            </div>
          )}
        </div>
      )}
    </div>
  );
};

export default FileUploadSection;