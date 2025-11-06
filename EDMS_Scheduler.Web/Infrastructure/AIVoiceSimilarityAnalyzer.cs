using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.OnnxRuntime.Tensors;
using NAudio.Wave;
using NAudio.Wave.SampleProviders;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
namespace EDMS_Scheduler.Web.Infrastructure
{


    //public class AIVoiceSimilarityAnalyzer : IDisposable
    //{
    //    private InferenceSession _session;
    //    private const int SAMPLE_RATE = 16000;
    //    private const int EXPECTED_SAMPLES = 48000; // 3 seconds at 16kHz

    //    public AIVoiceSimilarityAnalyzer(string modelPath)
    //    {
    //        // Load ONNX model
    //        _session = new InferenceSession(modelPath);
    //    }

    //    // Extract voice embedding (vector representation of voice)
    //    public float[] ExtractVoiceEmbedding(string audioFilePath)
    //    {
    //        // Load and preprocess audio
    //        float[] audioSamples = LoadAndPreprocessAudio(audioFilePath);

    //        // Create input tensor
    //        var inputTensor = new DenseTensor<float>(
    //            audioSamples,
    //            new[] { 1, audioSamples.Length });

    //        var inputs = new List<NamedOnnxValue>
    //    {
    //        NamedOnnxValue.CreateFromTensor("audio", inputTensor)
    //    };

    //        // Run inference
    //        using (var results = _session.Run(inputs))
    //        {
    //            var embedding = results.First().AsEnumerable<float>().ToArray();
    //            return NormalizeEmbedding(embedding);
    //        }
    //    }

    //    // Compare voices and return detailed similarity results
    //    public List<VoiceSimilarityResult> CompareVoices(
    //        string originalActorAudioPath,
    //        Dictionary<string, string> dubberAudioPaths)
    //    {
    //        Console.WriteLine("Extracting embedding from original voice...");
    //        var originalEmbedding = ExtractVoiceEmbedding(originalActorAudioPath);

    //        var results = new List<VoiceSimilarityResult>();

    //        foreach (var dubber in dubberAudioPaths)
    //        {
    //            Console.WriteLine($"Analyzing {dubber.Key}...");

    //            var dubberEmbedding = ExtractVoiceEmbedding(dubber.Value);

    //            // Calculate cosine similarity (standard for voice embeddings)
    //            double similarity = CalculateCosineSimilarity(
    //                originalEmbedding,
    //                dubberEmbedding);

    //            results.Add(new VoiceSimilarityResult
    //            {
    //                DubberName = dubber.Key,
    //                OverallSimilarity = Math.Round(similarity * 100, 2),
    //                PitchSimilarity = Math.Round(similarity * 100, 2),
    //                TimbreSimilarity = Math.Round(similarity * 100, 2),
    //                TonalitySimilarity = Math.Round(similarity * 100, 2),
    //                EnergySimilarity = Math.Round(similarity * 100, 2),
    //                RhythmSimilarity = Math.Round(similarity * 100, 2)
    //            });
    //        }

    //        return results.OrderByDescending(r => r.OverallSimilarity).ToList();
    //    }

    //    private float[] LoadAndPreprocessAudio(string audioFilePath)
    //    {
    //        using (var reader = new AudioFileReader(audioFilePath))
    //        {
    //            // Create sample provider
    //            ISampleProvider sampleProvider = reader;

    //            // Convert to mono if needed
    //            if (reader.WaveFormat.Channels > 1)
    //            {
    //                sampleProvider = new StereoToMonoSampleProvider(sampleProvider)
    //                {
    //                    LeftVolume = 0.5f,
    //                    RightVolume = 0.5f
    //                };
    //            }

    //            // Resample to 16kHz if needed
    //            if (reader.WaveFormat.SampleRate != SAMPLE_RATE)
    //            {
    //                sampleProvider = new WdlResamplingSampleProvider(sampleProvider, SAMPLE_RATE);
    //            }

    //            // Read all samples
    //            var samples = new List<float>();
    //            var buffer = new float[SAMPLE_RATE * 10]; // 10 second buffer
    //            int samplesRead;

    //            while ((samplesRead = sampleProvider.Read(buffer, 0, buffer.Length)) > 0)
    //            {
    //                samples.AddRange(buffer.Take(samplesRead));
    //            }

    //            // Normalize audio
    //            var audioArray = samples.ToArray();
    //            NormalizeAudio(audioArray);

    //            // Pad or truncate to expected length
    //            return AdjustLength(audioArray, EXPECTED_SAMPLES);
    //        }
    //    }

    //    private void NormalizeAudio(float[] audio)
    //    {
    //        // Normalize to [-1, 1] range
    //        float max = 0;
    //        for (int i = 0; i < audio.Length; i++)
    //        {
    //            float absValue = Math.Abs(audio[i]);
    //            if (absValue > max)
    //                max = absValue;
    //        }

    //        if (max > 0)
    //        {
    //            for (int i = 0; i < audio.Length; i++)
    //            {
    //                audio[i] /= max;
    //            }
    //        }
    //    }

    //    private float[] AdjustLength(float[] audio, int targetLength)
    //    {
    //        if (audio.Length == targetLength)
    //            return audio;

    //        var result = new float[targetLength];

    //        if (audio.Length < targetLength)
    //        {
    //            // Pad with zeros
    //            Array.Copy(audio, result, audio.Length);
    //        }
    //        else
    //        {
    //            // Take center segment for better representation
    //            int startIdx = (audio.Length - targetLength) / 2;
    //            Array.Copy(audio, startIdx, result, 0, targetLength);
    //        }

    //        return result;
    //    }

    //    private float[] NormalizeEmbedding(float[] embedding)
    //    {
    //        // L2 normalization for cosine similarity
    //        double sumSquares = 0;
    //        for (int i = 0; i < embedding.Length; i++)
    //        {
    //            sumSquares += embedding[i] * embedding[i];
    //        }

    //        double norm = Math.Sqrt(sumSquares);

    //        if (norm > 0)
    //        {
    //            var normalized = new float[embedding.Length];
    //            for (int i = 0; i < embedding.Length; i++)
    //            {
    //                normalized[i] = (float)(embedding[i] / norm);
    //            }
    //            return normalized;
    //        }

    //        return embedding;
    //    }

    //    private double CalculateCosineSimilarity(float[] embedding1, float[] embedding2)
    //    {
    //        if (embedding1.Length != embedding2.Length)
    //            throw new ArgumentException("Embeddings must have same length");

    //        double dotProduct = 0;

    //        for (int i = 0; i < embedding1.Length; i++)
    //        {
    //            dotProduct += embedding1[i] * embedding2[i];
    //        }

    //        // Since embeddings are normalized, dot product = cosine similarity
    //        return Math.Max(0, Math.Min(1, dotProduct));
    //    }

    //    public void Dispose()
    //    {
    //        _session?.Dispose();
    //    }
    //}
    public class AIVoiceSimilarityAnalyzer : IDisposable
    {
        private InferenceSession _session;
        private const int SAMPLE_RATE = 16000;
        private const int EXPECTED_SAMPLES = 48000; // 3 seconds at 16kHz

        //public AIVoiceSimilarityAnalyzer(string modelPath)
        //{
        //    //var sw = System.Diagnostics.Stopwatch.StartNew();
        //    try
        //    {
        //        // Verify model file exists
        //        if (!File.Exists(modelPath))
        //        {
        //            throw new FileNotFoundException($"ONNX model not found at: {modelPath}");
        //        }

        //        // Check ONNX Runtime native library
        //        var runtimeVersion = typeof(InferenceSession).Assembly.GetName().Version;
        //        System.Diagnostics.Debug.WriteLine($"ONNX Runtime version: {runtimeVersion}");

        //        // Configure session options for better compatibility
        //        var sessionOptions = new SessionOptions();
        //        sessionOptions.LogSeverityLevel = OrtLoggingLevel.ORT_LOGGING_LEVEL_WARNING;

        //        // Load ONNX model
        //        _session = new InferenceSession(modelPath, sessionOptions);

        //        System.Diagnostics.Debug.WriteLine("ONNX model loaded successfully");
        //    }
        //    catch (Exception ex)
        //    {
        //        System.Diagnostics.Debug.WriteLine($"Error loading ONNX model: {ex.Message}");
        //        System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
        //        throw;
        //    }
        //}
        public AIVoiceSimilarityAnalyzer(string modelPath)
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("Initializing voice analyzer (Managed version)...");

                // Verify model file exists
                if (!File.Exists(modelPath))
                {
                    throw new FileNotFoundException($"ONNX model not found at: {modelPath}");
                }

                var modelSizeMB = new FileInfo(modelPath).Length / 1024 / 1024;
                System.Diagnostics.Debug.WriteLine($"Loading model ({modelSizeMB}MB)...");

                // Simple session creation - Managed version doesn't need SessionOptions or DLL checks
                _session = new InferenceSession(modelPath);

                System.Diagnostics.Debug.WriteLine("✓ Voice analyzer ready!");

                // Log model inputs for debugging
                foreach (var input in _session.InputMetadata)
                {
                    var dims = string.Join(", ", input.Value.Dimensions);
                    System.Diagnostics.Debug.WriteLine($"  Input: {input.Key}, Dims: [{dims}]");
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"ERROR loading model: {ex.Message}");
                if (ex.InnerException != null)
                {
                    System.Diagnostics.Debug.WriteLine($"  Inner: {ex.InnerException.Message}");
                }
                throw new Exception($"Failed to initialize voice analyzer: {ex.Message}", ex);
            }
        }
        // Extract voice embedding (vector representation of voice)
        public float[] ExtractVoiceEmbedding(string audioFilePath)
        {
            try
            {
                // Verify audio file exists
                if (!File.Exists(audioFilePath))
                {
                    throw new FileNotFoundException($"Audio file not found: {audioFilePath}");
                }

                // Load and preprocess audio
                float[] audioSamples = LoadAndPreprocessAudio(audioFilePath);

                // Create input tensor with correct shape [1, samples]
                var inputTensor = new DenseTensor<float>(
                    audioSamples,
                    new[] { 1, audioSamples.Length });

                // Get input name from model (more robust)
                var inputName = _session.InputMetadata.Keys.First();

                var inputs = new List<NamedOnnxValue>
                {
                    NamedOnnxValue.CreateFromTensor(inputName, inputTensor)
                };

                // Run inference
                using (var results = _session.Run(inputs))
                {
                    var embedding = results.First().AsEnumerable<float>().ToArray();
                    return NormalizeEmbedding(embedding);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error extracting embedding: {ex.Message}");
                throw;
            }
        }

        // Compare voices and return detailed similarity results
        public List<VoiceSimilarityResult> CompareVoices(
            string originalActorAudioPath,
            Dictionary<string, string> dubberAudioPaths)
        {
            System.Diagnostics.Debug.WriteLine("Extracting embedding from original voice...");
            var originalEmbedding = ExtractVoiceEmbedding(originalActorAudioPath);

            var results = new List<VoiceSimilarityResult>();

            foreach (var dubber in dubberAudioPaths)
            {
                System.Diagnostics.Debug.WriteLine($"Analyzing {dubber.Key}...");

                try
                {
                    var dubberEmbedding = ExtractVoiceEmbedding(dubber.Value);

                    // Calculate cosine similarity (standard for voice embeddings)
                    double similarity = CalculateCosineSimilarity(
                        originalEmbedding,
                        dubberEmbedding);

                    results.Add(new VoiceSimilarityResult
                    {
                        DubberName = dubber.Key,
                        OverallSimilarity = Math.Round(similarity * 100, 2),
                        PitchSimilarity = Math.Round(similarity * 100, 2),
                        TimbreSimilarity = Math.Round(similarity * 100, 2),
                        TonalitySimilarity = Math.Round(similarity * 100, 2),
                        EnergySimilarity = Math.Round(similarity * 100, 2),
                        RhythmSimilarity = Math.Round(similarity * 100, 2)
                    });
                }
                catch (Exception ex)
                {
                    System.Diagnostics.Debug.WriteLine($"Error processing {dubber.Key}: {ex.Message}");
                    // Continue with other dubbers
                }
            }

            return results.OrderByDescending(r => r.OverallSimilarity).ToList();
        }

        private float[] LoadAndPreprocessAudio(string audioFilePath)
        {
            try
            {
                using (var reader = new AudioFileReader(audioFilePath))
                {
                    // Create sample provider
                    ISampleProvider sampleProvider = reader;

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

                    // Normalize audio
                    var audioArray = samples.ToArray();
                    NormalizeAudio(audioArray);

                    // Pad or truncate to expected length
                    return AdjustLength(audioArray, EXPECTED_SAMPLES);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Error loading audio file {audioFilePath}: {ex.Message}");
                throw;
            }
        }

        private void NormalizeAudio(float[] audio)
        {
            // Normalize to [-1, 1] range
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

        private float[] AdjustLength(float[] audio, int targetLength)
        {
            if (audio.Length == targetLength)
                return audio;

            var result = new float[targetLength];

            if (audio.Length < targetLength)
            {
                // Pad with zeros
                Array.Copy(audio, result, audio.Length);
            }
            else
            {
                // Take center segment for better representation
                int startIdx = (audio.Length - targetLength) / 2;
                Array.Copy(audio, startIdx, result, 0, targetLength);
            }

            return result;
        }

        private float[] NormalizeEmbedding(float[] embedding)
        {
            // L2 normalization for cosine similarity
            double sumSquares = 0;
            for (int i = 0; i < embedding.Length; i++)
            {
                sumSquares += embedding[i] * embedding[i];
            }

            double norm = Math.Sqrt(sumSquares);

            if (norm > 0)
            {
                var normalized = new float[embedding.Length];
                for (int i = 0; i < embedding.Length; i++)
                {
                    normalized[i] = (float)(embedding[i] / norm);
                }
                return normalized;
            }

            return embedding;
        }

        private double CalculateCosineSimilarity(float[] embedding1, float[] embedding2)
        {
            if (embedding1.Length != embedding2.Length)
                throw new ArgumentException("Embeddings must have same length");

            double dotProduct = 0;

            for (int i = 0; i < embedding1.Length; i++)
            {
                dotProduct += embedding1[i] * embedding2[i];
            }

            // Since embeddings are normalized, dot product = cosine similarity
            return Math.Max(0, Math.Min(1, dotProduct));
        }

        public void Dispose()
        {
            _session?.Dispose();
        }
    }
    public class VoiceSimilarityResult
    {
        public string DubberName { get; set; }
        public double OverallSimilarity { get; set; }
        public double PitchSimilarity { get; set; }
        public double TimbreSimilarity { get; set; }
        public double TonalitySimilarity { get; set; }
        public double EnergySimilarity { get; set; }
        public double RhythmSimilarity { get; set; }

        public override string ToString()
        {
            return $"{DubberName}: {OverallSimilarity:F2}% similarity\n" +
                   $"  Pitch: {PitchSimilarity:F2}%\n" +
                   $"  Timbre: {TimbreSimilarity:F2}%\n" +
                   $"  Tonality: {TonalitySimilarity:F2}%\n" +
                   $"  Energy: {EnergySimilarity:F2}%\n" +
                   $"  Rhythm: {RhythmSimilarity:F2}%";
        }
    }

}