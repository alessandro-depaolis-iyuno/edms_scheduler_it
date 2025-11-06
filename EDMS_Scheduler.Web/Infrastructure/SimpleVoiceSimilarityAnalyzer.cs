using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class SimpleVoiceSimilarityAnalyzer : IDisposable
    {
        private const int SAMPLE_RATE = 16000;

        public VoiceFeatures ExtractFeatures(string audioFilePath)
        {
            var samples = LoadAudio(audioFilePath);

            return new VoiceFeatures
            {
                AveragePitch = CalculateAveragePitch(samples),
                SpectralCentroid = CalculateSpectralCentroid(samples),
                Energy = CalculateEnergy(samples),
                ZeroCrossingRate = CalculateZCR(samples)
            };
        }

        public List<VoiceSimilarityResult> CompareVoices(
            string originalPath,
            Dictionary<string, string> dubberPaths)
        {
            var originalFeatures = ExtractFeatures(originalPath);
            var results = new List<VoiceSimilarityResult>();

            foreach (var dubber in dubberPaths)
            {
                var dubberFeatures = ExtractFeatures(dubber.Value);
                var similarity = CalculateSimilarity(originalFeatures, dubberFeatures);

                results.Add(new VoiceSimilarityResult
                {
                    DubberName = dubber.Key,
                    OverallSimilarity = similarity
                });
            }

            return results.OrderByDescending(r => r.OverallSimilarity).ToList();
        }

        private float[] LoadAudio(string filePath)
        {
            using (var reader = new AudioFileReader(filePath))
            {
                var samples = new List<float>();
                var buffer = new float[reader.WaveFormat.SampleRate];
                int samplesRead;

                while ((samplesRead = reader.Read(buffer, 0, buffer.Length)) > 0)
                {
                    samples.AddRange(buffer.Take(samplesRead));
                }

                return samples.ToArray();
            }
        }

        private double CalculateAveragePitch(float[] samples)
        {
            // Simple autocorrelation for pitch
            // Implement basic pitch detection
            return 150.0; // Placeholder
        }

        private double CalculateSpectralCentroid(float[] samples)
        {
            // Calculate spectral centroid
            return 2000.0; // Placeholder
        }

        private double CalculateEnergy(float[] samples)
        {
            return samples.Sum(s => s * s) / samples.Length;
        }

        private double CalculateZCR(float[] samples)
        {
            int crossings = 0;
            for (int i = 1; i < samples.Length; i++)
            {
                if ((samples[i] >= 0 && samples[i - 1] < 0) ||
                    (samples[i] < 0 && samples[i - 1] >= 0))
                {
                    crossings++;
                }
            }
            return crossings / (double)samples.Length;
        }

        public double CalculateSimilarity(VoiceFeatures f1, VoiceFeatures f2)
        {
            // Simple distance-based similarity
            var pitchDiff = Math.Abs(f1.AveragePitch - f2.AveragePitch) / Math.Max(f1.AveragePitch, f2.AveragePitch);
            var centroidDiff = Math.Abs(f1.SpectralCentroid - f2.SpectralCentroid) / Math.Max(f1.SpectralCentroid, f2.SpectralCentroid);
            var energyDiff = Math.Abs(f1.Energy - f2.Energy) / Math.Max(f1.Energy, f2.Energy);

            var avgDiff = (pitchDiff + centroidDiff + energyDiff) / 3.0;
            return Math.Max(0, (1 - avgDiff) * 100);
        }

        public void Dispose() { }
    }

    public class VoiceFeatures
    {
        public double AveragePitch { get; set; }
        public double SpectralCentroid { get; set; }
        public double Energy { get; set; }
        public double ZeroCrossingRate { get; set; }
    }
}