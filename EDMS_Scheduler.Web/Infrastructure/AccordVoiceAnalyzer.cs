//using Accord.Audio;
//using Accord.Audio.Formats;
//using NAudio.Wave;
//using NAudio.Wave.SampleProviders;
//using System;
//using System.Collections.Generic;
//using System.IO;
//using System.Linq;

//namespace EDMS_Scheduler.Web.Infrastructure
//{
//    /// <summary>
//    /// Voice similarity analyzer using Accord.NET
//    /// Pure C# implementation with no native dependencies
//    /// </summary>
//    public class AccordVoiceAnalyzer : IDisposable
//    {
//        private const int SAMPLE_RATE = 16000;
//        private const int FRAME_SIZE = 512;
//        private const int HOP_SIZE = 256;

//        public class VoiceFeatures
//        {
//            // MFCC (Mel-frequency cepstral coefficients) - 13 coefficients
//            public double[] MFCC { get; set; }

//            // Pitch statistics
//            public double MeanPitch { get; set; }
//            public double PitchStdDev { get; set; }

//            // Energy statistics
//            public double MeanEnergy { get; set; }
//            public double EnergyStdDev { get; set; }

//            // Spectral features
//            public double SpectralCentroid { get; set; }
//            public double SpectralRolloff { get; set; }
//            public double ZeroCrossingRate { get; set; }

//            // Rhythm/tempo features
//            public double TempoVariability { get; set; }
//        }

//        /// <summary>
//        /// Extract comprehensive voice features from audio file
//        /// </summary>
//        public VoiceFeatures ExtractFeatures(string audioFilePath)
//        {
//            try
//            {
//                System.Diagnostics.Debug.WriteLine($"Extracting features from: {Path.GetFileName(audioFilePath)}");

//                // Load and preprocess audio
//                float[] audioSamples = LoadAndPreprocessAudio(audioFilePath);

//                // Extract all features
//                var features = new VoiceFeatures
//                {
//                    MFCC = ExtractMFCC(audioSamples),
//                    ZeroCrossingRate = CalculateZeroCrossingRate(audioSamples)
//                };

//                // Pitch analysis
//                var pitchStats = ExtractPitchStatistics(audioSamples);
//                features.MeanPitch = pitchStats.mean;
//                features.PitchStdDev = pitchStats.stdDev;

//                // Energy analysis
//                var energyStats = CalculateEnergyStatistics(audioSamples);
//                features.MeanEnergy = energyStats.mean;
//                features.EnergyStdDev = energyStats.stdDev;

//                // Spectral features
//                features.SpectralCentroid = CalculateSpectralCentroid(audioSamples);
//                features.SpectralRolloff = CalculateSpectralRolloff(audioSamples);
//                features.TempoVariability = CalculateTempoVariability(audioSamples);

//                return features;
//            }
//            catch (Exception ex)
//            {
//                System.Diagnostics.Debug.WriteLine($"Error extracting features: {ex.Message}");
//                throw;
//            }
//        }

//        /// <summary>
//        /// Calculate similarity between two voice feature sets
//        /// Returns percentage (0-100)
//        /// </summary>
//        public double CalculateSimilarity(VoiceFeatures features1, VoiceFeatures features2)
//        {
//            // Weight factors for different features (tuned for voice similarity)
//            const double MFCC_WEIGHT = 0.35;
//            const double PITCH_WEIGHT = 0.25;
//            const double ENERGY_WEIGHT = 0.15;
//            const double SPECTRAL_WEIGHT = 0.15;
//            const double RHYTHM_WEIGHT = 0.10;

//            // MFCC similarity (cosine similarity)
//            double mfccSim = CalculateCosineSimilarity(features1.MFCC, features2.MFCC);

//            // Pitch similarity (normalized difference)
//            double pitchDiff = Math.Abs(features1.MeanPitch - features2.MeanPitch);
//            double pitchSim = 1.0 / (1.0 + pitchDiff / 100.0); // Normalize to 0-1

//            // Pitch variability similarity
//            double pitchVarDiff = Math.Abs(features1.PitchStdDev - features2.PitchStdDev);
//            double pitchVarSim = 1.0 / (1.0 + pitchVarDiff / 50.0);

//            // Average pitch similarities
//            double overallPitchSim = (pitchSim + pitchVarSim) / 2.0;

//            // Energy similarity
//            double energyDiff = Math.Abs(features1.MeanEnergy - features2.MeanEnergy);
//            double energySim = 1.0 / (1.0 + energyDiff / 0.3);

//            // Spectral similarity
//            double spectralCentroidDiff = Math.Abs(features1.SpectralCentroid - features2.SpectralCentroid);
//            double spectralCentroidSim = 1.0 / (1.0 + spectralCentroidDiff / 1000.0);

//            double spectralRolloffDiff = Math.Abs(features1.SpectralRolloff - features2.SpectralRolloff);
//            double spectralRolloffSim = 1.0 / (1.0 + spectralRolloffDiff / 2000.0);

//            double zcrDiff = Math.Abs(features1.ZeroCrossingRate - features2.ZeroCrossingRate);
//            double zcrSim = 1.0 / (1.0 + zcrDiff / 0.05);

//            double overallSpectralSim = (spectralCentroidSim + spectralRolloffSim + zcrSim) / 3.0;

//            // Rhythm similarity
//            double rhythmDiff = Math.Abs(features1.TempoVariability - features2.TempoVariability);
//            double rhythmSim = 1.0 / (1.0 + rhythmDiff / 0.5);

//            // Weighted combination
//            double totalSimilarity =
//                (mfccSim * MFCC_WEIGHT) +
//                (overallPitchSim * PITCH_WEIGHT) +
//                (energySim * ENERGY_WEIGHT) +
//                (overallSpectralSim * SPECTRAL_WEIGHT) +
//                (rhythmSim * RHYTHM_WEIGHT);

//            // Convert to percentage and ensure 0-100 range
//            return Math.Max(0, Math.Min(100, totalSimilarity * 100));
//        }
//        private float[] LoadAndPreprocessAudio(string audioFilePath)
//        {
//            WaveStream reader = null;

//            try
//            {
//                // Try to read the file
//                reader = new MediaFoundationReader(audioFilePath);

//                ISampleProvider sampleProvider = reader.ToSampleProvider();

//                // Convert to mono if needed
//                if (reader.WaveFormat.Channels > 1)
//                {
//                    sampleProvider = new StereoToMonoSampleProvider(sampleProvider)
//                    {
//                        LeftVolume = 0.5f,
//                        RightVolume = 0.5f
//                    };
//                }

//                // Resample to 16kHz if needed
//                if (reader.WaveFormat.SampleRate != SAMPLE_RATE)
//                {
//                    sampleProvider = new WdlResamplingSampleProvider(sampleProvider, SAMPLE_RATE);
//                }

//                // Read all samples
//                var samples = new List<float>();
//                var buffer = new float[SAMPLE_RATE * 10]; // 10 second buffer
//                int samplesRead;

//                while ((samplesRead = sampleProvider.Read(buffer, 0, buffer.Length)) > 0)
//                {
//                    samples.AddRange(buffer.Take(samplesRead));
//                }

//                var audioArray = samples.ToArray();
//                NormalizeAudio(audioArray);

//                return audioArray;
//            }
//            finally
//            {
//                reader?.Dispose();
//            }
//        }
//        private float[] NOTWORKINGLoadAndPreprocessAudio(string audioFilePath)
//        {
//            WaveStream reader = null;

//            try
//            {
//                string extension = Path.GetExtension(audioFilePath).ToLowerInvariant();

//                // Use format-specific readers to avoid ACM issues
//                switch (extension)
//                {
//                    case ".mp3":
//                        reader = new Mp3FileReader(audioFilePath);
//                        break;
//                    case ".wav":
//                        reader = new WaveFileReader(audioFilePath);
//                        break;
//                    case ".aiff":
//                        reader = new AiffFileReader(audioFilePath);
//                        break;
//                    default:
//                        // Fallback to MediaFoundationReader (more reliable than AudioFileReader)
//                        reader = new MediaFoundationReader(audioFilePath);
//                        break;
//                }

//                ISampleProvider sampleProvider = reader.ToSampleProvider();

//                // Convert to mono if needed
//                if (reader.WaveFormat.Channels > 1)
//                {
//                    sampleProvider = new StereoToMonoSampleProvider(sampleProvider)
//                    {
//                        LeftVolume = 0.5f,
//                        RightVolume = 0.5f
//                    };
//                }

//                // Resample to 16kHz if needed
//                if (reader.WaveFormat.SampleRate != SAMPLE_RATE)
//                {
//                    sampleProvider = new WdlResamplingSampleProvider(sampleProvider, SAMPLE_RATE);
//                }

//                // Read all samples
//                var samples = new List<float>();
//                var buffer = new float[SAMPLE_RATE * 10]; // 10 second buffer
//                int samplesRead;

//                while ((samplesRead = sampleProvider.Read(buffer, 0, buffer.Length)) > 0)
//                {
//                    samples.AddRange(buffer.Take(samplesRead));
//                }

//                var audioArray = samples.ToArray();
//                NormalizeAudio(audioArray);

//                return audioArray;
//            }
//            finally
//            {
//                reader?.Dispose();
//            }
//        }
//        private float[] OLDLoadAndPreprocessAudio(string audioFilePath)
//        {
//            using (var reader = new AudioFileReader(audioFilePath))
//            {
//                ISampleProvider sampleProvider = reader;

//                // Convert to mono if needed
//                if (reader.WaveFormat.Channels > 1)
//                {
//                    sampleProvider = new StereoToMonoSampleProvider(sampleProvider)
//                    {
//                        LeftVolume = 0.5f,
//                        RightVolume = 0.5f
//                    };
//                }

//                // Resample to 16kHz if needed
//                if (reader.WaveFormat.SampleRate != SAMPLE_RATE)
//                {
//                    sampleProvider = new WdlResamplingSampleProvider(sampleProvider, SAMPLE_RATE);
//                }

//                // Read all samples
//                var samples = new List<float>();
//                var buffer = new float[SAMPLE_RATE * 10]; // 10 second buffer
//                int samplesRead;

//                while ((samplesRead = sampleProvider.Read(buffer, 0, buffer.Length)) > 0)
//                {
//                    samples.AddRange(buffer.Take(samplesRead));
//                }

//                var audioArray = samples.ToArray();
//                NormalizeAudio(audioArray);

//                return audioArray;
//            }
//        }

//        private void NormalizeAudio(float[] audio)
//        {
//            float max = 0;
//            for (int i = 0; i < audio.Length; i++)
//            {
//                float absValue = Math.Abs(audio[i]);
//                if (absValue > max)
//                    max = absValue;
//            }

//            if (max > 0)
//            {
//                for (int i = 0; i < audio.Length; i++)
//                {
//                    audio[i] /= max;
//                }
//            }
//        }

//        private double[] ExtractMFCC(float[] audio)
//        {
//            // Simplified MFCC extraction
//            // Extract 13 MFCC coefficients averaged over the entire audio
//            int numFrames = (audio.Length - FRAME_SIZE) / HOP_SIZE;
//            var mfccFrames = new List<double[]>();

//            for (int i = 0; i < numFrames; i++)
//            {
//                int start = i * HOP_SIZE;
//                var frame = audio.Skip(start).Take(FRAME_SIZE).Select(x => (double)x).ToArray();

//                // Apply Hamming window
//                ApplyHammingWindow(frame);

//                // Compute power spectrum
//                var powerSpectrum = ComputePowerSpectrum(frame);

//                // Apply Mel filterbank
//                var melSpectrum = ApplyMelFilterbank(powerSpectrum, 13);

//                mfccFrames.Add(melSpectrum);
//            }

//            // Average MFCC across all frames
//            var avgMFCC = new double[13];
//            for (int i = 0; i < 13; i++)
//            {
//                avgMFCC[i] = mfccFrames.Average(frame => frame[i]);
//            }

//            return avgMFCC;
//        }

//        private (double mean, double stdDev) ExtractPitchStatistics(float[] audio)
//        {
//            var pitches = new List<double>();
//            int windowSize = SAMPLE_RATE / 20; // 50ms windows
//            int hopSize = windowSize / 2;

//            for (int i = 0; i < audio.Length - windowSize; i += hopSize)
//            {
//                var window = audio.Skip(i).Take(windowSize).ToArray();
//                double pitch = EstimatePitchAutocorrelation(window);

//                if (pitch > 50 && pitch < 500) // Valid speech range
//                {
//                    pitches.Add(pitch);
//                }
//            }

//            if (pitches.Count == 0)
//                return (0, 0);

//            double mean = pitches.Average();
//            double variance = pitches.Select(p => Math.Pow(p - mean, 2)).Average();
//            double stdDev = Math.Sqrt(variance);

//            return (mean, stdDev);
//        }

//        private double EstimatePitchAutocorrelation(float[] signal)
//        {
//            int minLag = SAMPLE_RATE / 500; // ~500 Hz max
//            int maxLag = SAMPLE_RATE / 50;   // ~50 Hz min

//            double maxCorr = 0;
//            int bestLag = 0;

//            for (int lag = minLag; lag < maxLag && lag < signal.Length / 2; lag++)
//            {
//                double corr = 0;
//                for (int i = 0; i < signal.Length - lag; i++)
//                {
//                    corr += signal[i] * signal[i + lag];
//                }

//                if (corr > maxCorr)
//                {
//                    maxCorr = corr;
//                    bestLag = lag;
//                }
//            }

//            return bestLag > 0 ? (double)SAMPLE_RATE / bestLag : 0;
//        }

//        private (double mean, double stdDev) CalculateEnergyStatistics(float[] audio)
//        {
//            var energies = new List<double>();
//            int windowSize = FRAME_SIZE;
//            int hopSize = HOP_SIZE;

//            for (int i = 0; i < audio.Length - windowSize; i += hopSize)
//            {
//                double energy = 0;
//                for (int j = 0; j < windowSize; j++)
//                {
//                    energy += audio[i + j] * audio[i + j];
//                }
//                energy = Math.Sqrt(energy / windowSize);
//                energies.Add(energy);
//            }

//            double mean = energies.Average();
//            double variance = energies.Select(e => Math.Pow(e - mean, 2)).Average();
//            double stdDev = Math.Sqrt(variance);

//            return (mean, stdDev);
//        }

//        private double CalculateSpectralCentroid(float[] audio)
//        {
//            int numFrames = (audio.Length - FRAME_SIZE) / HOP_SIZE;
//            var centroids = new List<double>();

//            for (int i = 0; i < numFrames; i++)
//            {
//                int start = i * HOP_SIZE;
//                var frame = audio.Skip(start).Take(FRAME_SIZE).Select(x => (double)x).ToArray();

//                ApplyHammingWindow(frame);
//                var spectrum = ComputePowerSpectrum(frame);

//                double sumWeighted = 0;
//                double sumMagnitudes = 0;

//                for (int j = 0; j < spectrum.Length; j++)
//                {
//                    double frequency = j * SAMPLE_RATE / (double)FRAME_SIZE;
//                    sumWeighted += frequency * spectrum[j];
//                    sumMagnitudes += spectrum[j];
//                }

//                if (sumMagnitudes > 0)
//                {
//                    centroids.Add(sumWeighted / sumMagnitudes);
//                }
//            }

//            return centroids.Count > 0 ? centroids.Average() : 0;
//        }

//        private double CalculateSpectralRolloff(float[] audio)
//        {
//            int numFrames = (audio.Length - FRAME_SIZE) / HOP_SIZE;
//            var rolloffs = new List<double>();

//            for (int i = 0; i < numFrames; i++)
//            {
//                int start = i * HOP_SIZE;
//                var frame = audio.Skip(start).Take(FRAME_SIZE).Select(x => (double)x).ToArray();

//                ApplyHammingWindow(frame);
//                var spectrum = ComputePowerSpectrum(frame);

//                double totalEnergy = spectrum.Sum();
//                double threshold = 0.85 * totalEnergy;
//                double cumulativeEnergy = 0;

//                for (int j = 0; j < spectrum.Length; j++)
//                {
//                    cumulativeEnergy += spectrum[j];
//                    if (cumulativeEnergy >= threshold)
//                    {
//                        double frequency = j * SAMPLE_RATE / (double)FRAME_SIZE;
//                        rolloffs.Add(frequency);
//                        break;
//                    }
//                }
//            }

//            return rolloffs.Count > 0 ? rolloffs.Average() : 0;
//        }

//        private double CalculateZeroCrossingRate(float[] audio)
//        {
//            int crossings = 0;
//            for (int i = 1; i < audio.Length; i++)
//            {
//                if ((audio[i] >= 0 && audio[i - 1] < 0) || (audio[i] < 0 && audio[i - 1] >= 0))
//                {
//                    crossings++;
//                }
//            }

//            return (double)crossings / audio.Length;
//        }

//        private double CalculateTempoVariability(float[] audio)
//        {
//            // Measure energy envelope variability as a proxy for tempo/rhythm variation
//            var energies = new List<double>();
//            int windowSize = SAMPLE_RATE / 10; // 100ms windows
//            int hopSize = windowSize / 2;

//            for (int i = 0; i < audio.Length - windowSize; i += hopSize)
//            {
//                double energy = 0;
//                for (int j = 0; j < windowSize; j++)
//                {
//                    energy += audio[i + j] * audio[i + j];
//                }
//                energies.Add(Math.Sqrt(energy / windowSize));
//            }

//            if (energies.Count < 2)
//                return 0;

//            // Calculate variability (standard deviation of energy changes)
//            var energyDeltas = new List<double>();
//            for (int i = 1; i < energies.Count; i++)
//            {
//                energyDeltas.Add(Math.Abs(energies[i] - energies[i - 1]));
//            }

//            double mean = energyDeltas.Average();
//            double variance = energyDeltas.Select(d => Math.Pow(d - mean, 2)).Average();

//            return Math.Sqrt(variance);
//        }

//        private void ApplyHammingWindow(double[] frame)
//        {
//            int n = frame.Length;
//            for (int i = 0; i < n; i++)
//            {
//                frame[i] *= 0.54 - 0.46 * Math.Cos(2 * Math.PI * i / (n - 1));
//            }
//        }

//        private double[] ComputePowerSpectrum(double[] frame)
//        {
//            // Simple magnitude spectrum (no FFT library needed for basic implementation)
//            // For production, consider using Accord.Math.FFT
//            int n = frame.Length;
//            var spectrum = new double[n / 2];

//            for (int k = 0; k < spectrum.Length; k++)
//            {
//                double real = 0;
//                double imag = 0;

//                for (int i = 0; i < n; i++)
//                {
//                    double angle = -2 * Math.PI * k * i / n;
//                    real += frame[i] * Math.Cos(angle);
//                    imag += frame[i] * Math.Sin(angle);
//                }

//                spectrum[k] = Math.Sqrt(real * real + imag * imag);
//            }

//            return spectrum;
//        }

//        private double[] ApplyMelFilterbank(double[] powerSpectrum, int numFilters)
//        {
//            // Simplified Mel filterbank
//            var melSpectrum = new double[numFilters];
//            int filterWidth = powerSpectrum.Length / numFilters;

//            for (int i = 0; i < numFilters; i++)
//            {
//                int start = i * filterWidth;
//                int end = Math.Min(start + filterWidth, powerSpectrum.Length);

//                double sum = 0;
//                for (int j = start; j < end; j++)
//                {
//                    sum += powerSpectrum[j];
//                }

//                melSpectrum[i] = Math.Log(sum + 1e-10); // Log for MFCC
//            }

//            return melSpectrum;
//        }

//        private double CalculateCosineSimilarity(double[] vector1, double[] vector2)
//        {
//            if (vector1.Length != vector2.Length)
//                return 0;

//            double dotProduct = 0;
//            double norm1 = 0;
//            double norm2 = 0;

//            for (int i = 0; i < vector1.Length; i++)
//            {
//                dotProduct += vector1[i] * vector2[i];
//                norm1 += vector1[i] * vector1[i];
//                norm2 += vector2[i] * vector2[i];
//            }

//            if (norm1 == 0 || norm2 == 0)
//                return 0;

//            return dotProduct / (Math.Sqrt(norm1) * Math.Sqrt(norm2));
//        }

//        public void Dispose()
//        {
//            // Nothing to dispose - all managed resources
//        }
//    }
//}

using Accord.Audio;
using Accord.Audio.Formats;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace EDMS_Scheduler.Web.Infrastructure
{
    /// <summary>
    /// Voice similarity analyzer using Accord.NET
    /// Pure C# implementation with no native dependencies
    /// OPTIMIZED VERSION with better performance and gender discrimination
    /// </summary>
    public class AccordVoiceAnalyzer : IDisposable
    {
        private const int SAMPLE_RATE = 16000;
        private const int FRAME_SIZE = 512;
        private const int HOP_SIZE = 256;

        // Gender pitch ranges (Hz)
        private const double MALE_PITCH_MIN = 85;
        private const double MALE_PITCH_MAX = 180;
        private const double FEMALE_PITCH_MIN = 165;
        private const double FEMALE_PITCH_MAX = 255;

        public class VoiceFeatures
        {
            // MFCC (Mel-frequency cepstral coefficients) - 13 coefficients
            public double[] MFCC { get; set; }

            // Pitch statistics
            public double MeanPitch { get; set; }
            public double PitchStdDev { get; set; }

            // Gender classification based on pitch
            public string EstimatedGender { get; set; } // "Male", "Female", or "Unknown"

            // Energy statistics
            public double MeanEnergy { get; set; }
            public double EnergyStdDev { get; set; }

            // Spectral features
            public double SpectralCentroid { get; set; }
            public double SpectralRolloff { get; set; }
            public double ZeroCrossingRate { get; set; }

            // Rhythm/tempo features
            public double TempoVariability { get; set; }
        }

        /// <summary>
        /// Extract comprehensive voice features from audio file
        /// </summary>
        public VoiceFeatures ExtractFeatures(string audioFilePath)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine($"Extracting features from: {Path.GetFileName(audioFilePath)}");

                // Load and preprocess audio
                float[] audioSamples = LoadAndPreprocessAudio(audioFilePath);

                // Extract all features
                var features = new VoiceFeatures
                {
                    MFCC = ExtractMFCC(audioSamples),
                    ZeroCrossingRate = CalculateZeroCrossingRate(audioSamples)
                };

                // Pitch analysis
                var pitchStats = ExtractPitchStatistics(audioSamples);
                features.MeanPitch = pitchStats.mean;
                features.PitchStdDev = pitchStats.stdDev;

                // Estimate gender based on pitch
                features.EstimatedGender = EstimateGender(pitchStats.mean);

                // Energy analysis
                var energyStats = CalculateEnergyStatistics(audioSamples);
                features.MeanEnergy = energyStats.mean;
                features.EnergyStdDev = energyStats.stdDev;

                // Spectral features
                features.SpectralCentroid = CalculateSpectralCentroid(audioSamples);
                features.SpectralRolloff = CalculateSpectralRolloff(audioSamples);
                features.TempoVariability = CalculateTempoVariability(audioSamples);

                System.Diagnostics.Debug.WriteLine($"Gender: {features.EstimatedGender}, Pitch: {features.MeanPitch:F2} Hz");

                return features;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error extracting features: {ex.Message}");
                throw;
            }
        }

        /// <summary>
        /// Estimate gender based on pitch range
        /// </summary>
        private string EstimateGender(double meanPitch)
        {
            if (meanPitch >= MALE_PITCH_MIN && meanPitch <= MALE_PITCH_MAX)
                return "Male";
            else if (meanPitch >= FEMALE_PITCH_MIN && meanPitch <= FEMALE_PITCH_MAX)
                return "Female";
            else
                return "Unknown";
        }

        /// <summary>
        /// Calculate similarity between two voice feature sets
        /// Returns percentage (0-100)
        /// </summary>
        public double CalculateSimilarity(VoiceFeatures features1, VoiceFeatures features2)
        {
            // CRITICAL: Check gender mismatch first
            // If genders are different and both detected, apply heavy penalty
            if (features1.EstimatedGender != "Unknown" &&
                features2.EstimatedGender != "Unknown" &&
                features1.EstimatedGender != features2.EstimatedGender)
            {
                System.Diagnostics.Debug.WriteLine($"Gender mismatch detected: {features1.EstimatedGender} vs {features2.EstimatedGender}");

                // Return low similarity for gender mismatch
                // Still calculate some similarity for other features, but cap it low
                double otherFeaturesSim = CalculateNonPitchSimilarity(features1, features2);
                return Math.Min(40, otherFeaturesSim * 0.5); // Max 40% for different genders
            }

            // Weight factors for same-gender comparison (adjusted weights)
            const double MFCC_WEIGHT = 0.30;
            const double PITCH_WEIGHT = 0.35;  // Increased from 0.25
            const double ENERGY_WEIGHT = 0.15;
            const double SPECTRAL_WEIGHT = 0.12;
            const double RHYTHM_WEIGHT = 0.08;

            // MFCC similarity (cosine similarity)
            double mfccSim = CalculateCosineSimilarity(features1.MFCC, features2.MFCC);

            // Pitch similarity (improved normalization for better discrimination)
            double pitchDiff = Math.Abs(features1.MeanPitch - features2.MeanPitch);

            // Much steeper penalty for pitch differences
            // 20 Hz difference -> ~0.83 similarity
            // 50 Hz difference -> ~0.5 similarity
            // 100 Hz difference -> ~0.2 similarity
            double pitchSim = 1.0 / (1.0 + pitchDiff / 30.0); // Changed from 100.0 to 30.0

            // Pitch variability similarity (also improved)
            double pitchVarDiff = Math.Abs(features1.PitchStdDev - features2.PitchStdDev);
            double pitchVarSim = 1.0 / (1.0 + pitchVarDiff / 20.0); // Changed from 50.0 to 20.0

            // Average pitch similarities
            double overallPitchSim = (pitchSim + pitchVarSim) / 2.0;

            // Energy similarity
            double energyDiff = Math.Abs(features1.MeanEnergy - features2.MeanEnergy);
            double energySim = 1.0 / (1.0 + energyDiff / 0.3);

            // Spectral similarity
            double spectralCentroidDiff = Math.Abs(features1.SpectralCentroid - features2.SpectralCentroid);
            double spectralCentroidSim = 1.0 / (1.0 + spectralCentroidDiff / 1000.0);

            double spectralRolloffDiff = Math.Abs(features1.SpectralRolloff - features2.SpectralRolloff);
            double spectralRolloffSim = 1.0 / (1.0 + spectralRolloffDiff / 2000.0);

            double zcrDiff = Math.Abs(features1.ZeroCrossingRate - features2.ZeroCrossingRate);
            double zcrSim = 1.0 / (1.0 + zcrDiff / 0.05);

            double overallSpectralSim = (spectralCentroidSim + spectralRolloffSim + zcrSim) / 3.0;

            // Rhythm similarity
            double rhythmDiff = Math.Abs(features1.TempoVariability - features2.TempoVariability);
            double rhythmSim = 1.0 / (1.0 + rhythmDiff / 0.5);

            // Weighted combination
            double totalSimilarity =
                (mfccSim * MFCC_WEIGHT) +
                (overallPitchSim * PITCH_WEIGHT) +
                (energySim * ENERGY_WEIGHT) +
                (overallSpectralSim * SPECTRAL_WEIGHT) +
                (rhythmSim * RHYTHM_WEIGHT);

            // Convert to percentage and ensure 0-100 range
            return Math.Max(0, Math.Min(100, totalSimilarity * 100));
        }

        /// <summary>
        /// Calculate similarity excluding pitch features (for cross-gender comparison)
        /// </summary>
        private double CalculateNonPitchSimilarity(VoiceFeatures features1, VoiceFeatures features2)
        {
            // Weight factors excluding pitch
            const double MFCC_WEIGHT = 0.45;
            const double ENERGY_WEIGHT = 0.25;
            const double SPECTRAL_WEIGHT = 0.20;
            const double RHYTHM_WEIGHT = 0.10;

            double mfccSim = CalculateCosineSimilarity(features1.MFCC, features2.MFCC);

            double energyDiff = Math.Abs(features1.MeanEnergy - features2.MeanEnergy);
            double energySim = 1.0 / (1.0 + energyDiff / 0.3);

            double spectralCentroidDiff = Math.Abs(features1.SpectralCentroid - features2.SpectralCentroid);
            double spectralCentroidSim = 1.0 / (1.0 + spectralCentroidDiff / 1000.0);

            double spectralRolloffDiff = Math.Abs(features1.SpectralRolloff - features2.SpectralRolloff);
            double spectralRolloffSim = 1.0 / (1.0 + spectralRolloffDiff / 2000.0);

            double zcrDiff = Math.Abs(features1.ZeroCrossingRate - features2.ZeroCrossingRate);
            double zcrSim = 1.0 / (1.0 + zcrDiff / 0.05);

            double overallSpectralSim = (spectralCentroidSim + spectralRolloffSim + zcrSim) / 3.0;

            double rhythmDiff = Math.Abs(features1.TempoVariability - features2.TempoVariability);
            double rhythmSim = 1.0 / (1.0 + rhythmDiff / 0.5);

            double totalSimilarity =
                (mfccSim * MFCC_WEIGHT) +
                (energySim * ENERGY_WEIGHT) +
                (overallSpectralSim * SPECTRAL_WEIGHT) +
                (rhythmSim * RHYTHM_WEIGHT);

            return totalSimilarity * 100;
        }

        private float[] LoadAndPreprocessAudio(string audioFilePath)
        {
            WaveStream reader = null;

            try
            {
                // Try to read the file
                reader = new MediaFoundationReader(audioFilePath);

                ISampleProvider sampleProvider = reader.ToSampleProvider();

                // Convert to mono if needed
                if (reader.WaveFormat.Channels > 1)
                {
                    sampleProvider = new StereoToMonoSampleProvider(sampleProvider)
                    {
                        LeftVolume = 0.5f,
                        RightVolume = 0.5f
                    };
                }

                // Resample to 16kHz if needed
                if (reader.WaveFormat.SampleRate != SAMPLE_RATE)
                {
                    sampleProvider = new WdlResamplingSampleProvider(sampleProvider, SAMPLE_RATE);
                }

                // Read all samples
                var samples = new List<float>();
                var buffer = new float[SAMPLE_RATE * 10]; // 10 second buffer
                int samplesRead;

                while ((samplesRead = sampleProvider.Read(buffer, 0, buffer.Length)) > 0)
                {
                    samples.AddRange(buffer.Take(samplesRead));
                }

                var audioArray = samples.ToArray();
                NormalizeAudio(audioArray);

                return audioArray;
            }
            finally
            {
                reader?.Dispose();
            }
        }

        private void NormalizeAudio(float[] audio)
        {
            float max = 0;
            for (int i = 0; i < audio.Length; i++)
            {
                float absValue = Math.Abs(audio[i]);
                if (absValue > max)
                    max = absValue;
            }

            if (max > 0)
            {
                for (int i = 0; i < audio.Length; i++)
                {
                    audio[i] /= max;
                }
            }
        }

        private double[] ExtractMFCC(float[] audio)
        {
            // Simplified MFCC extraction
            // Extract 13 MFCC coefficients averaged over the entire audio
            int numFrames = (audio.Length - FRAME_SIZE) / HOP_SIZE;

            // Optimize: process fewer frames for speed (every 3rd frame)
            int frameStep = 3;
            var mfccFrames = new List<double[]>();

            for (int i = 0; i < numFrames; i += frameStep)
            {
                int start = i * HOP_SIZE;
                var frame = audio.Skip(start).Take(FRAME_SIZE).Select(x => (double)x).ToArray();

                // Apply Hamming window
                ApplyHammingWindow(frame);

                // Compute power spectrum (now using FFT)
                var powerSpectrum = ComputePowerSpectrum(frame);

                // Apply Mel filterbank
                var melSpectrum = ApplyMelFilterbank(powerSpectrum, 13);

                mfccFrames.Add(melSpectrum);
            }

            // Average MFCC across all frames
            var avgMFCC = new double[13];
            for (int i = 0; i < 13; i++)
            {
                avgMFCC[i] = mfccFrames.Average(frame => frame[i]);
            }

            return avgMFCC;
        }

        private (double mean, double stdDev) ExtractPitchStatistics(float[] audio)
        {
            var pitches = new List<double>();
            int windowSize = SAMPLE_RATE / 20; // 50ms windows
            int hopSize = windowSize / 2;

            // Optimize: process fewer windows
            int windowStep = 2;

            for (int i = 0; i < audio.Length - windowSize; i += hopSize * windowStep)
            {
                var window = audio.Skip(i).Take(windowSize).ToArray();
                double pitch = EstimatePitchAutocorrelation(window);

                if (pitch > 50 && pitch < 500) // Valid speech range
                {
                    pitches.Add(pitch);
                }
            }

            if (pitches.Count == 0)
                return (0, 0);

            double mean = pitches.Average();
            double variance = pitches.Select(p => Math.Pow(p - mean, 2)).Average();
            double stdDev = Math.Sqrt(variance);

            return (mean, stdDev);
        }

        private double EstimatePitchAutocorrelation(float[] signal)
        {
            int minLag = SAMPLE_RATE / 500; // ~500 Hz max
            int maxLag = SAMPLE_RATE / 50;   // ~50 Hz min

            double maxCorr = 0;
            int bestLag = 0;

            for (int lag = minLag; lag < maxLag && lag < signal.Length / 2; lag++)
            {
                double corr = 0;
                for (int i = 0; i < signal.Length - lag; i++)
                {
                    corr += signal[i] * signal[i + lag];
                }

                if (corr > maxCorr)
                {
                    maxCorr = corr;
                    bestLag = lag;
                }
            }

            return bestLag > 0 ? (double)SAMPLE_RATE / bestLag : 0;
        }

        private (double mean, double stdDev) CalculateEnergyStatistics(float[] audio)
        {
            var energies = new List<double>();
            int windowSize = FRAME_SIZE;
            int hopSize = HOP_SIZE;

            // Optimize: process fewer frames
            int frameStep = 3;

            for (int i = 0; i < audio.Length - windowSize; i += hopSize * frameStep)
            {
                double energy = 0;
                for (int j = 0; j < windowSize; j++)
                {
                    energy += audio[i + j] * audio[i + j];
                }
                energy = Math.Sqrt(energy / windowSize);
                energies.Add(energy);
            }

            double mean = energies.Average();
            double variance = energies.Select(e => Math.Pow(e - mean, 2)).Average();
            double stdDev = Math.Sqrt(variance);

            return (mean, stdDev);
        }

        private double CalculateSpectralCentroid(float[] audio)
        {
            int numFrames = (audio.Length - FRAME_SIZE) / HOP_SIZE;
            var centroids = new List<double>();

            // Optimize: process fewer frames
            int frameStep = 3;

            for (int i = 0; i < numFrames; i += frameStep)
            {
                int start = i * HOP_SIZE;
                var frame = audio.Skip(start).Take(FRAME_SIZE).Select(x => (double)x).ToArray();

                ApplyHammingWindow(frame);
                var spectrum = ComputePowerSpectrum(frame);

                double sumWeighted = 0;
                double sumMagnitudes = 0;

                for (int j = 0; j < spectrum.Length; j++)
                {
                    double frequency = j * SAMPLE_RATE / (double)FRAME_SIZE;
                    sumWeighted += frequency * spectrum[j];
                    sumMagnitudes += spectrum[j];
                }

                if (sumMagnitudes > 0)
                {
                    centroids.Add(sumWeighted / sumMagnitudes);
                }
            }

            return centroids.Count > 0 ? centroids.Average() : 0;
        }

        private double CalculateSpectralRolloff(float[] audio)
        {
            int numFrames = (audio.Length - FRAME_SIZE) / HOP_SIZE;
            var rolloffs = new List<double>();

            // Optimize: process fewer frames
            int frameStep = 3;

            for (int i = 0; i < numFrames; i += frameStep)
            {
                int start = i * HOP_SIZE;
                var frame = audio.Skip(start).Take(FRAME_SIZE).Select(x => (double)x).ToArray();

                ApplyHammingWindow(frame);
                var spectrum = ComputePowerSpectrum(frame);

                double totalEnergy = spectrum.Sum();
                double threshold = 0.85 * totalEnergy;
                double cumulativeEnergy = 0;

                for (int j = 0; j < spectrum.Length; j++)
                {
                    cumulativeEnergy += spectrum[j];
                    if (cumulativeEnergy >= threshold)
                    {
                        double frequency = j * SAMPLE_RATE / (double)FRAME_SIZE;
                        rolloffs.Add(frequency);
                        break;
                    }
                }
            }

            return rolloffs.Count > 0 ? rolloffs.Average() : 0;
        }

        private double CalculateZeroCrossingRate(float[] audio)
        {
            int crossings = 0;
            // Optimize: check every 10th sample for speed
            for (int i = 10; i < audio.Length; i += 10)
            {
                if ((audio[i] >= 0 && audio[i - 10] < 0) || (audio[i] < 0 && audio[i - 10] >= 0))
                {
                    crossings++;
                }
            }

            return (double)crossings / (audio.Length / 10.0);
        }

        private double CalculateTempoVariability(float[] audio)
        {
            // Measure energy envelope variability as a proxy for tempo/rhythm variation
            var energies = new List<double>();
            int windowSize = SAMPLE_RATE / 10; // 100ms windows
            int hopSize = windowSize / 2;

            // Optimize: process fewer windows
            int windowStep = 2;

            for (int i = 0; i < audio.Length - windowSize; i += hopSize * windowStep)
            {
                double energy = 0;
                for (int j = 0; j < windowSize; j++)
                {
                    energy += audio[i + j] * audio[i + j];
                }
                energies.Add(Math.Sqrt(energy / windowSize));
            }

            if (energies.Count < 2)
                return 0;

            // Calculate variability (standard deviation of energy changes)
            var energyDeltas = new List<double>();
            for (int i = 1; i < energies.Count; i++)
            {
                energyDeltas.Add(Math.Abs(energies[i] - energies[i - 1]));
            }

            double mean = energyDeltas.Average();
            double variance = energyDeltas.Select(d => Math.Pow(d - mean, 2)).Average();

            return Math.Sqrt(variance);
        }

        private void ApplyHammingWindow(double[] frame)
        {
            int n = frame.Length;
            for (int i = 0; i < n; i++)
            {
                frame[i] *= 0.54 - 0.46 * Math.Cos(2 * Math.PI * i / (n - 1));
            }
        }

        private double[] ComputePowerSpectrum(double[] frame)
        {
            // Use Cooley-Tukey FFT algorithm for O(n log n) performance
            int n = frame.Length;

            // Ensure power of 2 for FFT
            int fftSize = 1;
            while (fftSize < n)
                fftSize *= 2;

            // Prepare complex array
            Complex[] complexSignal = new Complex[fftSize];
            for (int i = 0; i < n; i++)
            {
                complexSignal[i] = new Complex(frame[i], 0);
            }
            for (int i = n; i < fftSize; i++)
            {
                complexSignal[i] = Complex.Zero;
            }

            // Perform FFT
            FFT(complexSignal, false);

            // Compute magnitude spectrum (power spectrum)
            var spectrum = new double[fftSize / 2];
            for (int i = 0; i < spectrum.Length; i++)
            {
                spectrum[i] = complexSignal[i].Magnitude;
            }

            return spectrum;
        }

        /// <summary>
        /// Cooley-Tukey FFT algorithm (Radix-2)
        /// In-place computation for better performance
        /// </summary>
        private void FFT(Complex[] buffer, bool inverse)
        {
            int n = buffer.Length;
            int bits = (int)Math.Log(n, 2);

            // Bit-reversal permutation
            for (int i = 1; i < n - 1; i++)
            {
                int j = BitReverse(i, bits);
                if (i < j)
                {
                    Complex temp = buffer[i];
                    buffer[i] = buffer[j];
                    buffer[j] = temp;
                }
            }

            // Cooley-Tukey decimation-in-time radix-2 FFT
            for (int len = 2; len <= n; len *= 2)
            {
                double angle = (inverse ? 2 : -2) * Math.PI / len;
                Complex wlen = new Complex(Math.Cos(angle), Math.Sin(angle));

                for (int i = 0; i < n; i += len)
                {
                    Complex w = Complex.One;
                    for (int j = 0; j < len / 2; j++)
                    {
                        Complex u = buffer[i + j];
                        Complex v = w * buffer[i + j + len / 2];
                        buffer[i + j] = u + v;
                        buffer[i + j + len / 2] = u - v;
                        w *= wlen;
                    }
                }
            }

            // Normalize for inverse transform
            if (inverse)
            {
                for (int i = 0; i < n; i++)
                {
                    buffer[i] /= n;
                }
            }
        }

        /// <summary>
        /// Reverse bits of an integer
        /// </summary>
        private int BitReverse(int n, int bits)
        {
            int reversed = 0;
            for (int i = 0; i < bits; i++)
            {
                reversed = (reversed << 1) | (n & 1);
                n >>= 1;
            }
            return reversed;
        }

        private double[] ApplyMelFilterbank(double[] powerSpectrum, int numFilters)
        {
            // Simplified Mel filterbank
            var melSpectrum = new double[numFilters];
            int filterWidth = powerSpectrum.Length / numFilters;

            for (int i = 0; i < numFilters; i++)
            {
                int start = i * filterWidth;
                int end = Math.Min(start + filterWidth, powerSpectrum.Length);

                double sum = 0;
                for (int j = start; j < end; j++)
                {
                    sum += powerSpectrum[j];
                }

                melSpectrum[i] = Math.Log(sum + 1e-10); // Log for MFCC
            }

            return melSpectrum;
        }

        private double CalculateCosineSimilarity(double[] vector1, double[] vector2)
        {
            if (vector1.Length != vector2.Length)
                return 0;

            double dotProduct = 0;
            double norm1 = 0;
            double norm2 = 0;

            for (int i = 0; i < vector1.Length; i++)
            {
                dotProduct += vector1[i] * vector2[i];
                norm1 += vector1[i] * vector1[i];
                norm2 += vector2[i] * vector2[i];
            }

            if (norm1 == 0 || norm2 == 0)
                return 0;

            return dotProduct / (Math.Sqrt(norm1) * Math.Sqrt(norm2));
        }

        public void Dispose()
        {
            // Nothing to dispose - all managed resources
        }
    }
}