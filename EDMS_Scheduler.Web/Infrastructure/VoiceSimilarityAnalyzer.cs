using System;
using System.Collections.Generic;
using System.Linq;
using NAudio.Wave;
using MathNet.Numerics;
using MathNet.Numerics.IntegralTransforms;

namespace EDMS_Scheduler.Web.Infrastructure
{
    


 
    /// <summary>
    /// Advanced voice similarity analyzer using MFCC and additional acoustic features
    /// </summary>
    public class VoiceSimilarityAnalyzer
    {
        private const int SAMPLE_RATE = 16000;
        private const int FFT_SIZE = 512;
        private const int HOP_SIZE = 256;
        private const int NUM_MFCC = 13;
        private const int NUM_MEL_FILTERS = 26;
        
        /// <summary>
        /// Compare two audio files and return similarity percentage (0-100)
        /// </summary>
        public double CompareSimilarity(string audioFile1, string audioFile2)
        {
            try
            {
                // Extract features from both audio files
                var features1 = ExtractVoiceFeatures(audioFile1);
                var features2 = ExtractVoiceFeatures(audioFile2);

                if (features1 == null || features2 == null)
                    return 0;

                // Calculate similarity using multiple metrics
                double mfccSimilarity = CompareMFCC(features1.MFCC, features2.MFCC);
                double pitchSimilarity = ComparePitch(features1.Pitch, features2.Pitch);
                double energySimilarity = CompareEnergy(features1.Energy, features2.Energy);
                double spectralSimilarity = CompareSpectral(
                    features1.SpectralCentroid,
                    features2.SpectralCentroid);

                // Weighted combination (MFCC is most important)
                double finalSimilarity = (mfccSimilarity * 0.5) +
                                        (pitchSimilarity * 0.2) +
                                        (energySimilarity * 0.15) +
                                        (spectralSimilarity * 0.15);

                return Math.Round(finalSimilarity * 100, 2);
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error comparing audio files: {ex.Message}");
                return 0;
            }
        }

        /// <summary>
        /// Extract all acoustic features from an audio file
        /// </summary>
        private VoiceFeatures ExtractVoiceFeatures(string audioPath)
        {
            try
            {
                // Load and resample audio to 16kHz mono
                float[] samples = LoadAndResampleAudio(audioPath);

                if (samples == null || samples.Length == 0)
                    return null;

                var features = new VoiceFeatures
                {
                    MFCC = ExtractMFCC(samples),
                    Pitch = ExtractPitch(samples),
                    Energy = ExtractEnergy(samples),
                    SpectralCentroid = ExtractSpectralCentroid(samples),
                    ZeroCrossingRate = ExtractZeroCrossingRate(samples)
                };

                return features;
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error extracting features: {ex.Message}");
                return null;
            }
        }

        /// <summary>
        /// Load audio file and resample to target sample rate
        /// </summary>
        private float[] LoadAndResampleAudio(string audioPath)
        {
            using (var reader = new AudioFileReader(audioPath))
            {
                // Convert to mono if stereo
                var samples = new List<float>();
                var buffer = new float[reader.WaveFormat.SampleRate * 4]; // 4 seconds buffer

                int read;
                while ((read = reader.Read(buffer, 0, buffer.Length)) > 0)
                {
                    for (int i = 0; i < read; i += reader.WaveFormat.Channels)
                    {
                        // Average all channels to mono
                        float sum = 0;
                        for (int ch = 0; ch < reader.WaveFormat.Channels; ch++)
                        {
                            sum += buffer[i + ch];
                        }
                        samples.Add(sum / reader.WaveFormat.Channels);
                    }
                }

                // Resample if needed (simplified - for production use proper resampler)
                if (reader.WaveFormat.SampleRate != SAMPLE_RATE)
                {
                    return SimpleResample(samples.ToArray(), reader.WaveFormat.SampleRate, SAMPLE_RATE);
                }

                return samples.ToArray();
            }
        }

        /// <summary>
        /// Simple linear resampling (for production, use WdlResampler or similar)
        /// </summary>
        private float[] SimpleResample(float[] input, int inputRate, int outputRate)
        {
            double ratio = (double)inputRate / outputRate;
            int outputLength = (int)(input.Length / ratio);
            var output = new float[outputLength];

            for (int i = 0; i < outputLength; i++)
            {
                double srcIndex = i * ratio;
                int index = (int)srcIndex;

                if (index + 1 < input.Length)
                {
                    double fraction = srcIndex - index;
                    output[i] = (float)(input[index] * (1 - fraction) + input[index + 1] * fraction);
                }
                else if (index < input.Length)
                {
                    output[i] = input[index];
                }
            }

            return output;
        }

        #region MFCC Extraction

        /// <summary>
        /// Extract MFCC coefficients from audio samples
        /// </summary>
        private double[][] ExtractMFCC(float[] samples)
        {
            var mfccFrames = new List<double[]>();
            var melFilterbank = CreateMelFilterbank();

            // Process audio in overlapping frames
            for (int i = 0; i + FFT_SIZE <= samples.Length; i += HOP_SIZE)
            {
                var frame = new float[FFT_SIZE];
                Array.Copy(samples, i, frame, 0, FFT_SIZE);

                var mfcc = ComputeMFCCForFrame(frame, melFilterbank);
                mfccFrames.Add(mfcc);
            }

            return mfccFrames.ToArray();
        }

        /// <summary>
        /// Compute MFCC for a single audio frame
        /// </summary>
        private double[] ComputeMFCCForFrame(float[] frame, double[][] melFilterbank)
        {
            // Apply Hamming window to reduce spectral leakage
            var windowed = ApplyHammingWindow(frame);

            // Compute FFT
            var spectrum = ComputeFFT(windowed);
            var powerSpectrum = spectrum.Select(c => c * c).ToArray();

            // Apply Mel filterbank
            var melSpectrum = new double[NUM_MEL_FILTERS];
            for (int i = 0; i < NUM_MEL_FILTERS; i++)
            {
                double sum = 0;
                for (int j = 0; j < powerSpectrum.Length / 2; j++) // Use only positive frequencies
                {
                    sum += powerSpectrum[j] * melFilterbank[i][j];
                }
                // Apply logarithm (dB scale) with floor to avoid log(0)
                melSpectrum[i] = Math.Log(Math.Max(sum, 1e-10));
            }

            // Apply Discrete Cosine Transform (DCT) to get MFCC coefficients
            return ApplyDCT(melSpectrum, NUM_MFCC);
        }

        /// <summary>
        /// Apply Hamming window to reduce spectral leakage
        /// </summary>
        private float[] ApplyHammingWindow(float[] frame)
        {
            var windowed = new float[frame.Length];
            for (int i = 0; i < frame.Length; i++)
            {
                double window = 0.54 - 0.46 * Math.Cos(2 * Math.PI * i / (frame.Length - 1));
                windowed[i] = (float)(frame[i] * window);
            }
            return windowed;
        }

        /// <summary>
        /// Compute Fast Fourier Transform using MathNet.Numerics
        /// </summary>
        private double[] ComputeFFT(float[] samples)
        {
            var complex = samples.Select(s => new System.Numerics.Complex(s, 0)).ToArray();
            Fourier.Forward(complex, FourierOptions.Matlab);
            return complex.Select(c => c.Magnitude).ToArray();
        }

        /// <summary>
        /// Create Mel-scale filterbank for MFCC computation
        /// </summary>
        private double[][] CreateMelFilterbank()
        {
            double melMin = HzToMel(0);
            double melMax = HzToMel(SAMPLE_RATE / 2.0);

            // Create equally spaced points in Mel scale
            var melPoints = new double[NUM_MEL_FILTERS + 2];
            for (int i = 0; i < melPoints.Length; i++)
            {
                melPoints[i] = melMin + (melMax - melMin) * i / (NUM_MEL_FILTERS + 1);
            }

            // Convert back to Hz
            var hzPoints = melPoints.Select(MelToHz).ToArray();

            // Convert to FFT bin numbers
            var bins = hzPoints.Select(hz => (int)Math.Floor((FFT_SIZE + 1) * hz / SAMPLE_RATE)).ToArray();

            // Create triangular filters
            var filterbank = new double[NUM_MEL_FILTERS][];
            for (int i = 0; i < NUM_MEL_FILTERS; i++)
            {
                filterbank[i] = new double[FFT_SIZE / 2];

                int leftBin = bins[i];
                int centerBin = bins[i + 1];
                int rightBin = bins[i + 2];

                // Rising slope
                for (int j = leftBin; j < centerBin; j++)
                {
                    if (j < filterbank[i].Length)
                        filterbank[i][j] = (double)(j - leftBin) / (centerBin - leftBin);
                }

                // Falling slope
                for (int j = centerBin; j < rightBin; j++)
                {
                    if (j < filterbank[i].Length)
                        filterbank[i][j] = (double)(rightBin - j) / (rightBin - centerBin);
                }
            }

            return filterbank;
        }

        /// <summary>
        /// Convert frequency in Hz to Mel scale
        /// </summary>
        private double HzToMel(double hz)
        {
            return 2595.0 * Math.Log10(1.0 + hz / 700.0);
        }

        /// <summary>
        /// Convert frequency in Mel scale to Hz
        /// </summary>
        private double MelToHz(double mel)
        {
            return 700.0 * (Math.Pow(10.0, mel / 2595.0) - 1.0);
        }

        /// <summary>
        /// Apply Discrete Cosine Transform (Type-II)
        /// </summary>
        private double[] ApplyDCT(double[] input, int numCoefficients)
        {
            var output = new double[numCoefficients];
            int N = input.Length;

            for (int k = 0; k < numCoefficients; k++)
            {
                double sum = 0;
                for (int n = 0; n < N; n++)
                {
                    sum += input[n] * Math.Cos(Math.PI * k * (n + 0.5) / N);
                }
                output[k] = sum;
            }

            return output;
        }

        #endregion

        #region Pitch Extraction

        /// <summary>
        /// Extract pitch (fundamental frequency) using autocorrelation method
        /// </summary>
        private double[] ExtractPitch(float[] samples)
        {
            var pitchValues = new List<double>();

            for (int i = 0; i + FFT_SIZE <= samples.Length; i += HOP_SIZE)
            {
                var frame = new float[FFT_SIZE];
                Array.Copy(samples, i, frame, 0, FFT_SIZE);

                double pitch = EstimatePitch(frame);
                if (pitch > 0) // Only add valid pitch values
                    pitchValues.Add(pitch);
            }

            return pitchValues.ToArray();
        }

        /// <summary>
        /// Estimate pitch using autocorrelation
        /// </summary>
        private double EstimatePitch(float[] frame)
        {
            int minPeriod = (int)(SAMPLE_RATE / 500.0); // Max 500 Hz
            int maxPeriod = (int)(SAMPLE_RATE / 50.0);  // Min 50 Hz

            double maxCorr = 0;
            int bestPeriod = 0;

            // Autocorrelation
            for (int lag = minPeriod; lag < maxPeriod && lag < frame.Length / 2; lag++)
            {
                double corr = 0;
                for (int i = 0; i < frame.Length - lag; i++)
                {
                    corr += frame[i] * frame[i + lag];
                }

                if (corr > maxCorr)
                {
                    maxCorr = corr;
                    bestPeriod = lag;
                }
            }

            return bestPeriod > 0 ? (double)SAMPLE_RATE / bestPeriod : 0;
        }

        #endregion

        #region Energy and Spectral Features

        /// <summary>
        /// Extract energy (RMS) from audio frames
        /// </summary>
        private double[] ExtractEnergy(float[] samples)
        {
            var energyValues = new List<double>();

            for (int i = 0; i + FFT_SIZE <= samples.Length; i += HOP_SIZE)
            {
                double sum = 0;
                for (int j = 0; j < FFT_SIZE; j++)
                {
                    sum += samples[i + j] * samples[i + j];
                }
                double rms = Math.Sqrt(sum / FFT_SIZE);
                energyValues.Add(rms);
            }

            return energyValues.ToArray();
        }

        /// <summary>
        /// Extract spectral centroid (brightness of sound)
        /// </summary>
        private double[] ExtractSpectralCentroid(float[] samples)
        {
            var centroidValues = new List<double>();

            for (int i = 0; i + FFT_SIZE <= samples.Length; i += HOP_SIZE)
            {
                var frame = new float[FFT_SIZE];
                Array.Copy(samples, i, frame, 0, FFT_SIZE);

                var windowed = ApplyHammingWindow(frame);
                var spectrum = ComputeFFT(windowed);

                double numerator = 0;
                double denominator = 0;

                for (int j = 0; j < spectrum.Length / 2; j++)
                {
                    double freq = j * SAMPLE_RATE / (double)FFT_SIZE;
                    double mag = spectrum[j];
                    numerator += freq * mag;
                    denominator += mag;
                }

                double centroid = denominator > 0 ? numerator / denominator : 0;
                centroidValues.Add(centroid);
            }

            return centroidValues.ToArray();
        }

        /// <summary>
        /// Extract zero crossing rate (measure of signal noisiness)
        /// </summary>
        private double[] ExtractZeroCrossingRate(float[] samples)
        {
            var zcrValues = new List<double>();

            for (int i = 0; i + FFT_SIZE <= samples.Length; i += HOP_SIZE)
            {
                int crossings = 0;
                for (int j = i; j < i + FFT_SIZE - 1; j++)
                {
                    if ((samples[j] >= 0 && samples[j + 1] < 0) ||
                        (samples[j] < 0 && samples[j + 1] >= 0))
                    {
                        crossings++;
                    }
                }
                zcrValues.Add((double)crossings / FFT_SIZE);
            }

            return zcrValues.ToArray();
        }

        #endregion

        #region Similarity Comparison

        /// <summary>
        /// Compare MFCC features using Dynamic Time Warping (DTW)
        /// </summary>
        private double CompareMFCC(double[][] mfcc1, double[][] mfcc2)
        {
            // Use DTW to handle different lengths
            double distance = ComputeDTW(mfcc1, mfcc2);

            // Convert distance to similarity (0-1)
            // Normalize using empirical threshold
            double similarity = Math.Exp(-distance / 50.0);
            return Math.Max(0, Math.Min(1, similarity));
        }

        /// <summary>
        /// Dynamic Time Warping algorithm for sequence comparison
        /// </summary>
        private double ComputeDTW(double[][] seq1, double[][] seq2)
        {
            int n = seq1.Length;
            int m = seq2.Length;

            // DTW matrix
            var dtw = new double[n + 1, m + 1];

            // Initialize with infinity
            for (int i = 0; i <= n; i++)
                for (int j = 0; j <= m; j++)
                    dtw[i, j] = double.MaxValue;

            dtw[0, 0] = 0;

            // Fill DTW matrix
            for (int i = 1; i <= n; i++)
            {
                for (int j = 1; j <= m; j++)
                {
                    double cost = EuclideanDistance(seq1[i - 1], seq2[j - 1]);
                    dtw[i, j] = cost + Math.Min(Math.Min(dtw[i - 1, j], dtw[i, j - 1]), dtw[i - 1, j - 1]);
                }
            }

            return dtw[n, m] / (n + m); // Normalize by path length
        }

        /// <summary>
        /// Calculate Euclidean distance between two vectors
        /// </summary>
        private double EuclideanDistance(double[] vec1, double[] vec2)
        {
            double sum = 0;
            int length = Math.Min(vec1.Length, vec2.Length);

            for (int i = 0; i < length; i++)
            {
                double diff = vec1[i] - vec2[i];
                sum += diff * diff;
            }

            return Math.Sqrt(sum);
        }

        /// <summary>
        /// Compare pitch contours
        /// </summary>
        private double ComparePitch(double[] pitch1, double[] pitch2)
        {
            if (pitch1.Length == 0 || pitch2.Length == 0)
                return 0.5;

            double avgPitch1 = pitch1.Average();
            double avgPitch2 = pitch2.Average();

            // Compare average pitch and variance
            double pitchDiff = Math.Abs(avgPitch1 - avgPitch2);
            double maxDiff = Math.Max(avgPitch1, avgPitch2) * 0.3; // 30% tolerance

            double similarity = 1.0 - Math.Min(pitchDiff / maxDiff, 1.0);
            return Math.Max(0, Math.Min(1, similarity));
        }

        /// <summary>
        /// Compare energy levels
        /// </summary>
        private double CompareEnergy(double[] energy1, double[] energy2)
        {
            if (energy1.Length == 0 || energy2.Length == 0)
                return 0.5;

            double avgEnergy1 = energy1.Average();
            double avgEnergy2 = energy2.Average();

            double ratio = Math.Min(avgEnergy1, avgEnergy2) / Math.Max(avgEnergy1, avgEnergy2);
            return ratio;
        }

        /// <summary>
        /// Compare spectral centroid values
        /// </summary>
        private double CompareSpectral(double[] spec1, double[] spec2)
        {
            if (spec1.Length == 0 || spec2.Length == 0)
                return 0.5;

            double avgSpec1 = spec1.Average();
            double avgSpec2 = spec2.Average();

            double diff = Math.Abs(avgSpec1 - avgSpec2);
            double maxDiff = Math.Max(avgSpec1, avgSpec2) * 0.4; // 40% tolerance

            double similarity = 1.0 - Math.Min(diff / maxDiff, 1.0);
            return Math.Max(0, Math.Min(1, similarity));
        }

        #endregion
    }

    /// <summary>
    /// Container for all extracted voice features
    /// </summary>
    public class VoiceFeatures
    {
        public double[][] MFCC { get; set; }
        public double[] Pitch { get; set; }
        public double[] Energy { get; set; }
        public double[] SpectralCentroid { get; set; }
        public double[] ZeroCrossingRate { get; set; }
    }
}