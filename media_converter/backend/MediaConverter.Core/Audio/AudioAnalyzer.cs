using MediaConverter.Core.Models;

namespace MediaConverter.Core.Audio
{
    /// <summary>
    /// 音響分析エンジン
    /// NWavesライブラリを使用して音声ファイルから特徴量を抽出
    /// </summary>
    public class AudioAnalyzer
    {
        private const int DefaultSegmentCount = 25000;
        private const double MinVolumeDb = -60.0;
        private const double MaxVolumeDb = 0.0;
        private const double MinFrequencyHz = 80.0;
        private const double MaxFrequencyHz = 8000.0;
        private const double MaxMfccScore = 30.0;

        /// <summary>
        /// 音声ファイルを分析し、特徴量配列を返す
        /// </summary>
        /// <param name="audioData">音声データ</param>
        /// <param name="sampleRate">サンプリングレート</param>
        /// <param name="segmentCount">分割数（デフォルト25,000）</param>
        /// <returns>音響特徴量の配列</returns>
        public Task<AudioFeatures[]> AnalyzeAudio(float[] audioData, int sampleRate, int segmentCount = DefaultSegmentCount)
        {
            try
            {
                var features = new List<AudioFeatures>();
                var duration = (double)audioData.Length / sampleRate;
                var segmentDuration = duration / segmentCount;

                // 音声を指定された数のセグメントに分割して処理
                for (int i = 0; i < segmentCount; i++)
                {
                    var startTime = i * segmentDuration;
                    var endTime = (i + 1) * segmentDuration;
                    var startSample = (int)(startTime * sampleRate);
                    var endSample = Math.Min((int)(endTime * sampleRate), audioData.Length);

                    if (startSample >= endSample) continue;

                    // セグメントデータを抽出
                    var segmentLength = endSample - startSample;
                    var segmentData = new float[segmentLength];
                    Array.Copy(audioData, startSample, segmentData, 0, segmentLength);

                    // 三要素を抽出
                    var volume = ExtractVolume(segmentData);
                    var pitch = ExtractPitch(segmentData, sampleRate);
                    var timbre = ExtractTimbre(segmentData, sampleRate);

                    features.Add(new AudioFeatures
                    {
                        Volume = NormalizeVolume(volume),
                        Pitch = NormalizePitch(pitch),
                        Timbre = NormalizeTimbre(timbre),
                        StartTime = startTime,
                        EndTime = endTime
                    });
                }

                return Task.FromResult(features.ToArray());
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"音響分析中にエラーが発生しました: {ex.Message}", ex);
            }
        }

        /// <summary>
        /// RMS値から音量をdB値で取得
        /// </summary>
        private double ExtractVolume(float[] audioData)
        {
            if (audioData.Length == 0) return MinVolumeDb;

            // RMS (Root Mean Square) 値を計算
            var rms = Math.Sqrt(audioData.Select(x => (double)(x * x)).Average());
            
            // dB値に変換（20 * log10(RMS)）
            // 最小値を設定してlog(0)を避ける
            var dbValue = rms > 1e-10 ? 20.0 * Math.Log10(rms) : MinVolumeDb;
            
            // 範囲を制限
            return Math.Max(MinVolumeDb, Math.Min(MaxVolumeDb, dbValue));
        }

        /// <summary>
        /// シンプルで確実なピッチ検出
        /// </summary>
        private double ExtractPitch(float[] audioData, int sampleRate)
        {
            if (audioData.Length < 512)
            {
                return 440.0; // デフォルト値
            }

            try
            {
                // RMSで無音をチェック
                var rms = Math.Sqrt(audioData.Select(x => (double)(x * x)).Average());
                if (rms < 1e-6)
                {
                    return MinFrequencyHz; // 無音は最低周波数
                }

                // 自己相関とFFTの両方を試行
                var autocorrResult = TryAutocorrelation(audioData, sampleRate);
                if (autocorrResult > MinFrequencyHz && autocorrResult < MaxFrequencyHz)
                {
                    return autocorrResult;
                }
                
                // 自己相関が失敗した場合はFFTを使用
                return EstimatePitchFromFFT(audioData, sampleRate);
            }
            catch
            {
                return 440.0; // エラー時のデフォルト
            }
        }
        
        private double EstimatePitchFromFFT(float[] audioData, int sampleRate)
        {
            // 高精度FFTでピーク周波数を探す
            int fftSize = Math.Min(512, audioData.Length);
            if (fftSize < 32) return 440.0; // デフォルト値
            
            var maxMagnitude = 0.0;
            var peakFrequency = 440.0; // デフォルト値
            
            // 全周波数ビンを精密に計算（サンプリングなし）
            for (int k = 1; k < fftSize / 2; k++)
            {
                double frequency = (double)k * sampleRate / fftSize;
                if (frequency < MinFrequencyHz || frequency > MaxFrequencyHz) continue;
                
                // 正確なDFT計算
                double real = 0.0;
                double imag = 0.0;
                double omega = 2.0 * Math.PI * k / fftSize;
                
                // 全サンプルで計算（精度優先）
                for (int n = 0; n < fftSize; n++)
                {
                    real += audioData[n] * Math.Cos(omega * n);
                    imag -= audioData[n] * Math.Sin(omega * n);
                }
                
                double magnitude = Math.Sqrt(real * real + imag * imag);
                if (magnitude > maxMagnitude)
                {
                    maxMagnitude = magnitude;
                    peakFrequency = frequency;
                }
            }
            
            // ピークが見つからない場合のハンドリング
            if (maxMagnitude < 1e-6)
            {
                // RMSから推定
                var rms = Math.Sqrt(audioData.Select(x => (double)(x * x)).Average());
                if (rms > 1e-6)
                    return 440.0 + (rms - 0.35) * 1000; // RMSから簡易推定
                return 440.0;
            }
            
            return Math.Max(MinFrequencyHz, Math.Min(MaxFrequencyHz, peakFrequency));
        }

        /// <summary>
        /// 改善版: 実際の音響特徴に基づいた音色複雑度の計算
        /// </summary>
        private double ExtractTimbre(float[] audioData, int sampleRate)
        {
            if (audioData.Length < 256) 
            {
                // 短いセグメントは低複雑度とする
                return 1.0;
            }

            try
            {
                // RMSで無音をチェック
                var rms = Math.Sqrt(audioData.Select(x => (double)(x * x)).Average());
                if (rms < 1e-8)
                {
                    return 0.0; // 無音は複雑度ゼロ
                }
                
                // 改善された音色計算
                
                // 1. 周波数スペクトラムの幅を計算
                var spectrumSpread = CalculateSpectrumSpread(audioData, sampleRate);
                
                // 2. ゼロクロシングレート (音色の粗さ)
                var zeroCrossingRate = CalculateZeroCrossingRate(audioData);
                
                // 3. 高周波成分の比率
                var highFreqRatio = CalculateHighFrequencyRatio(audioData, sampleRate);
                
                // 4. 振幅変化率
                var amplitudeVariation = CalculateAmplitudeVariation(audioData);
                
                // 結合して総合音色スコアを計算 (0-30範囲)
                var combinedScore = (spectrumSpread * 0.4 + zeroCrossingRate * 0.3 + 
                                   highFreqRatio * 0.2 + amplitudeVariation * 0.1);
                
                return Math.Max(0.0, Math.Min(MaxMfccScore, combinedScore));
            }
            catch
            {
                // エラー時は低複雑度を返す
                return 2.0;
            }
        }
        
        /// <summary>
        /// 改善された自己相関ピッチ検出
        /// </summary>
        private double TryAutocorrelation(float[] audioData, int sampleRate)
        {
            if (audioData.Length < 256) return 0; // 無効値を返してFFTにフォールバック
            
            var windowSize = Math.Min(audioData.Length, 512);
            var maxCorrelation = 0.0;
            var bestPeriod = 0;
            
            // 周波数範囲を計算
            var minPeriod = Math.Max(5, (int)(sampleRate / MaxFrequencyHz));
            var maxPeriod = Math.Min(windowSize / 3, (int)(sampleRate / MinFrequencyHz));
            
            for (int period = minPeriod; period <= maxPeriod; period++)
            {
                var correlation = 0.0;
                var normalizer1 = 0.0;
                var normalizer2 = 0.0;
                
                var validSamples = windowSize - period;
                for (int i = 0; i < validSamples; i++)
                {
                    correlation += audioData[i] * audioData[i + period];
                    normalizer1 += audioData[i] * audioData[i];
                    normalizer2 += audioData[i + period] * audioData[i + period];
                }
                
                // 正規化された相関係数
                var denominator = Math.Sqrt(normalizer1 * normalizer2);
                if (denominator > 1e-10)
                {
                    correlation /= denominator;
                }
                
                if (correlation > maxCorrelation)
                {
                    maxCorrelation = correlation;
                    bestPeriod = period;
                }
            }
            
            // 相関が十分高い場合のみ結果を返す
            if (maxCorrelation > 0.3 && bestPeriod > 0)
            {
                return (double)sampleRate / bestPeriod;
            }
            
            return 0; // 無効値を返してFFTにフォールバック
        }
        
        private double CalculateSpectrumSpread(float[] audioData, int sampleRate)
        {
            // 簡易DFTでスペクトラムの幅を計算
            int fftSize = Math.Min(256, audioData.Length);
            if (fftSize < 32) return 1.0;
            
            var magnitudes = new double[fftSize / 2];
            double totalMagnitude = 0;
            
            // DFTで各周波数のパワーを計算
            for (int k = 1; k < fftSize / 2; k++)
            {
                double real = 0.0;
                double imag = 0.0;
                double omega = 2.0 * Math.PI * k / fftSize;
                
                for (int n = 0; n < fftSize; n++)
                {
                    real += audioData[n] * Math.Cos(omega * n);
                    imag -= audioData[n] * Math.Sin(omega * n);
                }
                
                magnitudes[k] = Math.Sqrt(real * real + imag * imag);
                totalMagnitude += magnitudes[k];
            }
            
            if (totalMagnitude < 1e-10) return 0.0;
            
            // スペクトラル重心を計算
            double centroid = 0;
            for (int k = 1; k < fftSize / 2; k++)
            {
                double frequency = (double)k * sampleRate / fftSize;
                centroid += frequency * magnitudes[k] / totalMagnitude;
            }
            
            // スペクトラルスプレッドを計算
            double spread = 0;
            for (int k = 1; k < fftSize / 2; k++)
            {
                double frequency = (double)k * sampleRate / fftSize;
                double diff = frequency - centroid;
                spread += diff * diff * magnitudes[k] / totalMagnitude;
            }
            
            spread = Math.Sqrt(spread);
            
            // 0-30範囲にスケーリング (幅広いスペクトラムほど高い値)
            return Math.Max(0.0, Math.Min(30.0, spread / 2000.0 * 30));
        }
        
        private double CalculateHighFrequencyRatio(float[] audioData, int sampleRate)
        {
            // 高周波成分の比率を計算
            int fftSize = Math.Min(256, audioData.Length);
            if (fftSize < 32) return 1.0;
            
            double lowFreqEnergy = 0;
            double highFreqEnergy = 0;
            double cutoffFreq = 2000.0; // 2kHzで高低を分ける
            
            for (int k = 1; k < fftSize / 2; k++)
            {
                double frequency = (double)k * sampleRate / fftSize;
                
                double real = 0.0;
                double imag = 0.0;
                double omega = 2.0 * Math.PI * k / fftSize;
                
                for (int n = 0; n < fftSize; n++)
                {
                    real += audioData[n] * Math.Cos(omega * n);
                    imag -= audioData[n] * Math.Sin(omega * n);
                }
                
                double magnitude = Math.Sqrt(real * real + imag * imag);
                
                if (frequency < cutoffFreq)
                    lowFreqEnergy += magnitude;
                else
                    highFreqEnergy += magnitude;
            }
            
            double totalEnergy = lowFreqEnergy + highFreqEnergy;
            if (totalEnergy < 1e-10) return 0.0;
            
            double ratio = highFreqEnergy / totalEnergy;
            
            // 0-30範囲にスケーリング
            return Math.Max(0.0, Math.Min(30.0, ratio * 30));
        }
        
        private double CalculateZeroCrossingRate(float[] audioData)
        {
            if (audioData.Length < 2) return 0.0;
            
            int crossings = 0;
            for (int i = 1; i < audioData.Length; i++)
            {
                if ((audioData[i] >= 0) != (audioData[i - 1] >= 0))
                    crossings++;
            }
            
            double rate = (double)crossings / audioData.Length;
            return Math.Max(0.0, Math.Min(30.0, rate * 200)); // 0-30範囲にスケーリング
        }
        
        private double CalculateAmplitudeVariation(float[] audioData)
        {
            if (audioData.Length < 4) return 0.0;
            
            // 振幅の変化率を計算
            double totalVariation = 0;
            for (int i = 1; i < audioData.Length; i++)
            {
                double diff = Math.Abs(audioData[i] - audioData[i - 1]);
                totalVariation += diff;
            }
            
            double avgVariation = totalVariation / (audioData.Length - 1);
            
            // 0-30範囲にスケーリング
            return Math.Max(0.0, Math.Min(30.0, avgVariation * 100));
        }

        /// <summary>
        /// 音量をdB値から0-100の範囲に正規化
        /// </summary>
        private double NormalizeVolume(double dbValue)
        {
            return Math.Max(0.0, Math.Min(100.0, (dbValue - MinVolumeDb) / (MaxVolumeDb - MinVolumeDb) * 100.0));
        }

        /// <summary>
        /// 周波数を0-100の範囲に対数スケールで正規化
        /// </summary>
        private double NormalizePitch(double hzValue)
        {
            // デバッグ情報を追加
            if (hzValue <= MinFrequencyHz)
            {
                return 0.0; // 最低周波数以下は0%
            }
            if (hzValue >= MaxFrequencyHz)
            {
                return 100.0; // 最高周波数以上は100%
            }
            
            var logMin = Math.Log(MinFrequencyHz);
            var logMax = Math.Log(MaxFrequencyHz);
            var logValue = Math.Log(hzValue);
            var normalized = (logValue - logMin) / (logMax - logMin) * 100.0;
            
            return Math.Max(0.0, Math.Min(100.0, normalized));
        }

        /// <summary>
        /// MFCC値を0-100の範囲に正規化
        /// </summary>
        private double NormalizeTimbre(double mfccScore)
        {
            return Math.Max(0.0, Math.Min(100.0, mfccScore / MaxMfccScore * 100.0));
        }

        #region 可逆変換用メソッド

        /// <summary>
        /// 音声ファイルの継続時間を取得（可逆変換用）
        /// </summary>
        public async Task<double> GetAudioDurationAsync(Stream audioStream)
        {
            audioStream.Position = 0;
            var bytes = new byte[audioStream.Length];
            await audioStream.ReadAsync(bytes, 0, bytes.Length);
            audioStream.Position = 0;
            
            if (bytes.Length < 44)
                throw new InvalidOperationException("無効なWAVファイルです");

            var sampleRate = BitConverter.ToInt32(bytes, 24);
            var bitsPerSample = BitConverter.ToInt16(bytes, 34);
            var channels = BitConverter.ToInt16(bytes, 22);

            var dataStart = 44;
            var dataLength = bytes.Length - dataStart;
            var sampleCount = dataLength / (bitsPerSample / 8) / channels;
            
            return (double)sampleCount / sampleRate;
        }

        /// <summary>
        /// 音声ファイルのサンプルレートを取得（可逆変換用）
        /// </summary>
        public async Task<int> GetSampleRateAsync(Stream audioStream)
        {
            audioStream.Position = 0;
            var bytes = new byte[44];
            await audioStream.ReadAsync(bytes, 0, 44);
            audioStream.Position = 0;
            
            if (bytes.Length < 44)
                throw new InvalidOperationException("無効なWAVファイルです");

            return BitConverter.ToInt32(bytes, 24);
        }

        /// <summary>
        /// 音響特徴量から音声データを生成
        /// </summary>
        public async Task<byte[]> GenerateAudioFromFeaturesAsync(AudioFeatures[] features)
        {
            // 仮実装：特徴量から音声データを合成
            var sampleRate = 44100;
            var duration = 10.0; // 10秒固定
            var totalSamples = (int)(duration * sampleRate);
            var audioData = new short[totalSamples];
            
            var samplesPerFeature = totalSamples / features.Length;
            
            for (int i = 0; i < features.Length; i++)
            {
                var feature = features[i];
                var frequency = 200 + (feature.Pitch / 100.0) * 1800; // 200-2000 Hz
                var amplitude = feature.Volume / 100.0 * 0.5; // 音量を制限
                
                var startSample = i * samplesPerFeature;
                var endSample = Math.Min(startSample + samplesPerFeature, totalSamples);
                
                for (int j = startSample; j < endSample; j++)
                {
                    var time = (double)j / sampleRate;
                    var sample = amplitude * Math.Sin(2 * Math.PI * frequency * time);
                    audioData[j] = (short)(sample * 32767);
                }
            }
            
            return await ConvertToWavBytesAsync(audioData, sampleRate);
        }

        /// <summary>
        /// 音声データをWAV形式のバイト配列に変換
        /// </summary>
        private async Task<byte[]> ConvertToWavBytesAsync(short[] audioData, int sampleRate)
        {
            using var memoryStream = new MemoryStream();
            using var writer = new BinaryWriter(memoryStream);
            
            // WAVヘッダーを作成
            var dataSize = audioData.Length * 2; // 16-bit samples
            var fileSize = dataSize + 36;
            
            // WAVヘッダー
            writer.Write("RIFF".ToCharArray());
            writer.Write(fileSize);
            writer.Write("WAVE".ToCharArray());
            writer.Write("fmt ".ToCharArray());
            writer.Write(16); // fmt chunk size
            writer.Write((short)1); // PCM format
            writer.Write((short)1); // mono
            writer.Write(sampleRate);
            writer.Write(sampleRate * 2); // byte rate
            writer.Write((short)2); // block align
            writer.Write((short)16); // bits per sample
            writer.Write("data".ToCharArray());
            writer.Write(dataSize);
            
            // 音声データ
            foreach (var sample in audioData)
            {
                writer.Write(sample);
            }
            
            return memoryStream.ToArray();
        }

        #endregion
    }
}
