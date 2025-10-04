// ピッチ検出の詳細デバッグテスト
Console.WriteLine("=== ピッチ検出詳細デバッグ ===\n");

var sampleRate = 44100;
var frequencies = new[] { 220.0, 440.0, 880.0, 1760.0 };

foreach (var targetFreq in frequencies)
{
    Console.WriteLine($"--- 目標周波数: {targetFreq}Hz ---");
    
    // 4.4周期分のデータを生成（441サンプル）
    var samples = 441;
    var audioData = new float[samples];
    
    for (int i = 0; i < samples; i++)
    {
        audioData[i] = (float)(0.5 * Math.Sin(2 * Math.PI * targetFreq * i / sampleRate));
    }
    
    // 期待される周期（サンプル数）
    var expectedPeriod = sampleRate / targetFreq;
    Console.WriteLine($"期待周期: {expectedPeriod:F1}サンプル");
    Console.WriteLine($"データ長: {samples}サンプル ({samples / expectedPeriod:F1}周期)");
    
    // 手動で自己相関をテスト
    TestAutocorrelation(audioData, sampleRate, targetFreq);
    
    // 手動でFFTをテスト  
    TestSimpleFFT(audioData, sampleRate, targetFreq);
    
    Console.WriteLine();
}

void TestAutocorrelation(float[] audioData, int sampleRate, double targetFreq)
{
    Console.WriteLine("自己相関テスト:");
    
    var minPeriod = (int)(sampleRate / 8000.0); // 8000Hz対応
    var maxPeriod = (int)(sampleRate / 80.0);   // 80Hz対応
    var expectedPeriod = (int)(sampleRate / targetFreq);
    
    double maxCorr = -1.0;
    int bestPeriod = 0;
    
    // 期待周期の前後をチェック
    var start = Math.Max(minPeriod, expectedPeriod - 20);
    var end = Math.Min(maxPeriod, expectedPeriod + 20);
    end = Math.Min(end, audioData.Length / 2);
    
    for (int period = start; period < end; period++)
    {
        double correlation = 0.0;
        double normalizer = 0.0;
        
        int validSamples = audioData.Length - period;
        for (int i = 0; i < validSamples; i++)
        {
            correlation += audioData[i] * audioData[i + period];
            normalizer += audioData[i] * audioData[i];
        }
        
        if (normalizer > 0)
            correlation /= normalizer;
            
        if (correlation > maxCorr)
        {
            maxCorr = correlation;
            bestPeriod = period;
        }
        
        // 期待周期付近の詳細ログ
        if (Math.Abs(period - expectedPeriod) <= 3)
        {
            Console.WriteLine($"  周期{period}: 相関={correlation:F4} (期待:{expectedPeriod})");
        }
    }
    
    var detectedFreq = bestPeriod > 0 ? sampleRate / (double)bestPeriod : 0;
    var error = Math.Abs(detectedFreq - targetFreq) / targetFreq * 100;
    
    Console.WriteLine($"  最高相関: {maxCorr:F4}, 周期: {bestPeriod}, 検出周波数: {detectedFreq:F1}Hz");
    Console.WriteLine($"  誤差: {error:F1}%");
}

void TestSimpleFFT(float[] audioData, int sampleRate, double targetFreq)
{
    Console.WriteLine("簡易FFTテスト:");
    
    int fftSize = Math.Min(256, audioData.Length);
    double maxMagnitude = 0.0;
    double peakFreq = 0.0;
    
    // 目標周波数付近をチェック
    var targetBin = (int)(targetFreq * fftSize / sampleRate);
    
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
        
        if (magnitude > maxMagnitude)
        {
            maxMagnitude = magnitude;
            peakFreq = frequency;
        }
        
        // 目標周波数付近の詳細ログ
        if (Math.Abs(k - targetBin) <= 2)
        {
            Console.WriteLine($"  bin{k} ({frequency:F1}Hz): magnitude={magnitude:F2}");
        }
    }
    
    var error = Math.Abs(peakFreq - targetFreq) / targetFreq * 100;
    Console.WriteLine($"  ピーク: {peakFreq:F1}Hz, magnitude: {maxMagnitude:F2}");
    Console.WriteLine($"  誤差: {error:F1}%");
}

