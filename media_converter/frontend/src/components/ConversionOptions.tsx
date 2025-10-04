import React from 'react';
import { ConversionOptions as ConversionOptionsType } from '../types';
import { getFileType } from '../services/apiClient';

interface ConversionOptionsProps {
  selectedFile: File | null;
  options: ConversionOptionsType;
  onChange: (options: ConversionOptionsType) => void;
  disabled?: boolean;
}

interface SliderProps {
  label: string;
  value: number;
  min: number;
  max: number;
  step: number;
  unit?: string;
  onChange: (value: number) => void;
  disabled?: boolean;
}

const Slider: React.FC<SliderProps> = ({
  label,
  value,
  min,
  max,
  step,
  unit = '',
  onChange,
  disabled = false
}) => {
  return (
    <div className="space-y-2">
      <div className="flex justify-between items-center">
        <label className="text-sm font-medium text-gray-700">{label}</label>
        <span className="text-sm text-gray-500">
          {value}{unit}
        </span>
      </div>
      <input
        type="range"
        min={min}
        max={max}
        step={step}
        value={value}
        onChange={(e) => onChange(parseFloat(e.target.value))}
        disabled={disabled}
        className={`
          w-full h-2 bg-gray-200 rounded-lg appearance-none cursor-pointer slider
          ${disabled ? 'opacity-50 cursor-not-allowed' : ''}
        `}
      />
    </div>
  );
};

interface SelectProps {
  label: string;
  value: string;
  options: { value: string; label: string }[];
  onChange: (value: string) => void;
  disabled?: boolean;
}

const Select: React.FC<SelectProps> = ({
  label,
  value,
  options,
  onChange,
  disabled = false
}) => {
  return (
    <div className="space-y-2">
      <label className="text-sm font-medium text-gray-700">{label}</label>
      <select
        value={value}
        onChange={(e) => onChange(e.target.value)}
        disabled={disabled}
        className={`
          w-full px-3 py-2 border border-gray-300 rounded-md shadow-sm bg-white
          focus:outline-none focus:ring-primary-500 focus:border-primary-500
          ${disabled ? 'bg-gray-50 text-gray-400 cursor-not-allowed' : 'text-gray-900'}
        `}
      >
        {options.map((option) => (
          <option key={option.value} value={option.value}>
            {option.label}
          </option>
        ))}
      </select>
    </div>
  );
};

const ConversionOptionsComponent: React.FC<ConversionOptionsProps> = ({
  selectedFile,
  options,
  onChange,
  disabled = false
}) => {
  if (!selectedFile) {
    return null;
  }

  const fileType = getFileType(selectedFile);

  const updateOptions = (newOptions: Partial<ConversionOptionsType>) => {
    onChange({ ...options, ...newOptions });
  };

  const renderImageToAudioOptions = () => (
    <div className="space-y-4">
      <h3 className="text-md font-medium text-gray-900 mb-3">
        音声変換設定
      </h3>
      
      <Slider
        label="再生時間"
        value={options.duration || 60}
        min={1}
        max={1000}
        step={1}
        unit="秒"
        onChange={(value) => updateOptions({ duration: value })}
        disabled={disabled}
      />

      <Select
        label="サンプルレート"
        value={options.sampleRate?.toString() || '44100'}
        options={[
          { value: '22050', label: '22,050 Hz' },
          { value: '44100', label: '44,100 Hz（標準）' },
          { value: '48000', label: '48,000 Hz（高音質）' }
        ]}
        onChange={(value) => updateOptions({ sampleRate: parseInt(value) })}
        disabled={disabled}
      />

      <Select
        label="出力フォーマット"
        value={options.outputFormat || 'wav'}
        options={[
          { value: 'wav', label: 'WAV（無圧縮）' },
          { value: 'mp3', label: 'MP3（圧縮）' }
        ]}
        onChange={(value) => updateOptions({ outputFormat: value as 'wav' | 'mp3' })}
        disabled={disabled}
      />

      <div className="text-xs text-gray-500 bg-gray-50 p-3 rounded">
        💡 ヒント: より長い再生時間とより高いサンプルレートは、より詳細な音声を生成しますが、処理時間も長くなります。
      </div>
    </div>
  );

  const renderAudioToImageOptions = () => (
    <div className="space-y-4">
      <h3 className="text-md font-medium text-gray-900 mb-3">
        画像変換設定
      </h3>
      
      <div className="grid grid-cols-2 gap-4">
        <Slider
          label="幅"
          value={options.imageSize?.width || 500}
          min={100}
          max={2000}
          step={50}
          unit="px"
          onChange={(value) => updateOptions({ 
            imageSize: { 
              width: value, 
              height: options.imageSize?.height || 500 
            }
          })}
          disabled={disabled}
        />

        <Slider
          label="高さ"
          value={options.imageSize?.height || 500}
          min={100}
          max={2000}
          step={50}
          unit="px"
          onChange={(value) => updateOptions({ 
            imageSize: { 
              width: options.imageSize?.width || 500, 
              height: value 
            }
          })}
          disabled={disabled}
        />
      </div>

      <div className="flex space-x-2">
        <button
          onClick={() => updateOptions({ imageSize: { width: 500, height: 500 } })}
          disabled={disabled}
          className={`
            flex-1 px-3 py-2 text-xs font-medium rounded border
            ${disabled
              ? 'border-gray-200 text-gray-400 cursor-not-allowed'
              : 'border-gray-300 text-gray-700 hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500'
            }
          `}
        >
          正方形
        </button>
        <button
          onClick={() => updateOptions({ imageSize: { width: 800, height: 600 } })}
          disabled={disabled}
          className={`
            flex-1 px-3 py-2 text-xs font-medium rounded border
            ${disabled
              ? 'border-gray-200 text-gray-400 cursor-not-allowed'
              : 'border-gray-300 text-gray-700 hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500'
            }
          `}
        >
          4:3
        </button>
        <button
          onClick={() => updateOptions({ imageSize: { width: 1920, height: 1080 } })}
          disabled={disabled}
          className={`
            flex-1 px-3 py-2 text-xs font-medium rounded border
            ${disabled
              ? 'border-gray-200 text-gray-400 cursor-not-allowed'
              : 'border-gray-300 text-gray-700 hover:bg-gray-50 focus:outline-none focus:ring-2 focus:ring-offset-2 focus:ring-primary-500'
            }
          `}
        >
          16:9
        </button>
      </div>

      <Select
        label="出力フォーマット"
        value={options.outputFormat || 'png'}
        options={[
          { value: 'png', label: 'PNG（無圧縮）' },
          { value: 'jpeg', label: 'JPEG（圧縮）' }
        ]}
        onChange={(value) => updateOptions({ outputFormat: value as 'png' | 'jpeg' })}
        disabled={disabled}
      />

      <div className="text-xs text-gray-500 bg-gray-50 p-3 rounded">
        💡 ヒント: より大きな画像サイズは、より詳細な視覚表現を生成しますが、処理時間も長くなります。
      </div>
    </div>
  );

  return (
    <div className="bg-white border border-gray-200 rounded-lg p-6">
      {fileType === 'image' && renderImageToAudioOptions()}
      {fileType === 'audio' && renderAudioToImageOptions()}
    </div>
  );
};

export default ConversionOptionsComponent;