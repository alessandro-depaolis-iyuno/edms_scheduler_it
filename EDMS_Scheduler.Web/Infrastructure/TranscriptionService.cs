using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

using EDMS_Scheduler.Web.Infrastructure;
using EDMS_Scheduler.Web.Models;
using Whisper.net;
using Whisper.net.Ggml;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class TranscriptionService : ITranscriptionService, IDisposable
    {
        private readonly string _modelPath;
        private WhisperProcessor _processor;
        private WhisperFactory _whisperFactory;

        //public TranscriptionService(string modelPath)
        //{
        //    _modelPath = modelPath;
        //    InitializeProcessor();
        //}
        public TranscriptionService(string modelPath)
        {
            _modelPath = modelPath;

            // Verifica che il modello esista
            if (!File.Exists(_modelPath))
            {
                throw new FileNotFoundException($"Modello Whisper non trovato: {_modelPath}");
            }

            Logger.Instance.Info($"TranscriptionService inizializzato con modello: {_modelPath}");
        }

        private void InitializeProcessor()
        {
            try
            {
                _whisperFactory = WhisperFactory.FromPath(_modelPath);
                _processor = _whisperFactory.CreateBuilder()
                    .WithLanguage("auto")
                    // Parametri ottimizzati per ridurre interferenze da musica/effetti
                    .WithTemperature(0.0f)                    // Predizioni più deterministiche
                    .WithNoSpeechThreshold(0.6f)              // Soglia più alta per rilevare silenzio
                    .WithLogProbThreshold(-1.0f)              // Filtro aggiuntivo per qualità
                    .Build();
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException($"Errore nell'inizializzazione del modello Whisper: {ex.Message}", ex);
            }
        }

        // Metodo alternativo con parametri personalizzabili per scenari specifici
        private WhisperProcessor CreateCustomProcessor(TranscriptionOptions options = null)
        {
            if (options == null)
                options = new TranscriptionOptions();

            return _whisperFactory.CreateBuilder()
                .WithLanguage(options.Language)
                .WithTemperature(options.Temperature)
                .WithNoSpeechThreshold(options.NoSpeechThreshold)
                .WithLogProbThreshold(options.LogProbThreshold)
                .WithPrompt(options.InitialPrompt) // Utile per contesti specifici
                .Build();
        }

        //1.2.1
        // TranscriptionService completamente compatibile con Whisper.NET 1.2.1
        public async Task<TranscriptionResult> TranscribeAudioAsync(string audioPath, TranscriptionOptions options = null)
        {
            var result = new TranscriptionResult
            {
                AudioFilePath = audioPath,
                ProcessedAt = DateTime.Now
            };

            try
            {
                if (!File.Exists(audioPath))
                {
                    result.Success = false;
                    result.ErrorMessage = $"File audio non trovato: {audioPath}";
                    return result;
                }

                Logger.Instance.Info($"Inizio trascrizione file: {audioPath}");

                // Per Whisper.NET 1.2.1 usiamo un approccio semplificato
                var transcriptionText = await TranscribeWithWhisper121Simple(audioPath, options);

                if (!string.IsNullOrWhiteSpace(transcriptionText))
                {
                    // Dividi il testo in segmenti basati su newline o punteggiatura
                    var segments = SplitIntoSegments(transcriptionText);

                    foreach (var segment in segments)
                    {
                        if (!string.IsNullOrWhiteSpace(segment.Text))
                        {
                            result.Segments.Add(new TranscriptionSegment
                            {
                                Id = result.Segments.Count + 1,
                                TimeCodeIn = TimeSpan.FromSeconds(segment.StartSeconds),
                                TimeCodeOut = TimeSpan.FromSeconds(segment.EndSeconds),
                                Text = CleanTranscriptionText(segment.Text),
                                Confidence = 0.8f // Valore fisso per 1.2.1
                            });
                        }
                    }

                    result.Success = true;
                    Logger.Instance.Info($"Trascrizione completata con {result.Segments.Count} segmenti");
                }
                else
                {
                    result.Success = false;
                    result.ErrorMessage = "Nessun testo trascritto dal file audio";
                }
            }
            catch (UnauthorizedAccessException ex)
            {
                result.Success = false;
                result.ErrorMessage = $"Accesso negato al file: {ex.Message}";
                Logger.Instance.Error($"Accesso negato: {ex.Message}");
            }
            catch (DirectoryNotFoundException ex)
            {
                result.Success = false;
                result.ErrorMessage = $"Percorso non trovato: {ex.Message}";
                Logger.Instance.Error($"Percorso non trovato: {ex.Message}");
            }
            catch (IOException ex)
            {
                result.Success = false;
                result.ErrorMessage = $"Errore di I/O durante la lettura del file: {ex.Message}";
                Logger.Instance.Error($"Errore I/O: {ex.Message}");
            }
            catch (TaskCanceledException)
            {
                result.Success = false;
                result.ErrorMessage = "Timeout durante la trascrizione";
                Logger.Instance.Error("Timeout durante la trascrizione");
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = $"Errore durante la trascrizione: {ex.Message}";
                Logger.Instance.Error($"Errore trascrizione: {ex.Message}");
            }

            return result;
        }

        // Versione semplificata per Whisper.NET 1.2.1 (senza event handlers)
        private async Task<string> OLDTranscribeWithWhisper121Simple(string audioPath, TranscriptionOptions options)
        {
            try
            {
                Logger.Instance.Info("Preparazione file audio...");

                // Converti il file se necessario
                string wavFile = await ConvertToPcmWavIfNeeded(audioPath);

                Logger.Instance.Info($"File preparato: {wavFile}");
                Logger.Instance.Info($"Caricamento modello: {_modelPath}");

                string transcriptionText = "";

                // Sintassi semplificata per Whisper.NET 1.2.1
                using (var whisperFactory = WhisperFactory.FromPath(_modelPath))
                {
                    Logger.Instance.Info("WhisperFactory creato");

                    var builder = whisperFactory.CreateBuilder();

                    // Configura il processore con opzioni se fornite
                    if (options != null)
                    {
                        if (!string.IsNullOrEmpty(options.Language))
                        {
                            builder = builder.WithLanguage(options.Language);
                        }
                        if (options.Translate)
                        {
                            builder = builder.WithTranslate();
                        }
                    }
                    else
                    {
                        builder = builder.WithLanguage("auto");
                    }

                    using (var processor = builder.Build())
                    {
                        Logger.Instance.Info("Processor creato, inizio trascrizione...");

                        using (var fileStream = File.OpenRead(wavFile))
                        {
                            // Whisper.NET 1.2.1 - approccio semplificato
                            await Task.Run(() =>
                            {
                                processor.Process(fileStream);
                                 
                            });

                            // Nota: In 1.2.1 potrebbe essere necessario un approccio diverso
                            // per ottenere il testo risultante. Questo dipende dall'API specifica.
                            transcriptionText = "Trascrizione completata"; // Placeholder
                            Logger.Instance.Info("Elaborazione Whisper completata");
                        }
                    }
                }

                // Cleanup file temporaneo
                if (wavFile != audioPath && File.Exists(wavFile))
                {
                    try
                    {
                        File.Delete(wavFile);
                        Logger.Instance.Info("File temporaneo eliminato");
                    }
                    catch (Exception ex)
                    {
                        Logger.Instance.Info($"Impossibile eliminare file temporaneo: {ex.Message}");
                    }
                }

                return transcriptionText;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Errore in TranscribeWithWhisper121Simple: {ex.Message}");
                throw;
            }
        }
        private async Task<string> TranscribeWithWhisper121Simple(string audioPath, TranscriptionOptions options)
        {
            try
            {
                Logger.Instance.Info("Preparing audio file...");

                // Convert file if needed
                string wavFile = await ConvertToPcmWavIfNeeded(audioPath);

                Logger.Instance.Info($"File prepared: {wavFile}");
                Logger.Instance.Info($"Loading model: {_modelPath}");

                var transcriptionSegments = new List<string>();

                // Simplified syntax for Whisper.NET 1.2.1
                using (var whisperFactory = WhisperFactory.FromPath(_modelPath))
                {
                    Logger.Instance.Info("WhisperFactory created");

                    var builder = whisperFactory.CreateBuilder();

                    // Configure processor with options if provided
                    if (options != null)
                    {
                        if (!string.IsNullOrEmpty(options.Language))
                        {
                            builder = builder.WithLanguage(options.Language);
                        }
                        if (options.Translate)
                        {
                            builder = builder.WithTranslate();
                        }
                    }
                    else
                    {
                        builder = builder.WithLanguage("auto");
                    }

                    using (var processor = builder.Build())
                    {
                        Logger.Instance.Info("Processor created, starting transcription...");

                        using (var fileStream = File.OpenRead(wavFile))
                        {
                            // Use the same approach as TranscribeAudioWithWhisper
                            var result = await processor.ProcessAsync(fileStream, CancellationToken.None).ToListAsync();

                            Logger.Instance.Info($"Whisper processing completed - {result.Count} segments found");

                            // Collect segment texts
                            foreach (var segment in result)
                            {
                                if (!string.IsNullOrWhiteSpace(segment.Text))
                                {
                                    transcriptionSegments.Add(segment.Text);
                                    Logger.Instance.Info($"Segment transcribed: {segment.Text}");
                                }
                            }
                        }
                    }
                }

                // Cleanup temporary file
                if (wavFile != audioPath && File.Exists(wavFile))
                {
                    try
                    {
                        File.Delete(wavFile);
                        Logger.Instance.Info("Temporary file deleted");
                    }
                    catch (Exception ex)
                    {
                        Logger.Instance.Info($"Unable to delete temporary file: {ex.Message}");
                    }
                }

                // Return concatenated transcription
                string finalText = string.Join(" ", transcriptionSegments);
                Logger.Instance.Info($"Final transcription length: {finalText.Length} characters");

                return finalText;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in TranscribeWithWhisper121Simple: {ex.Message}");
                throw;
            }
        }
        // Converte file audio in PCM WAV 16kHz se necessario
        private async Task<string> ConvertToPcmWavIfNeeded(string inputPath)
        {
            try
            {
                // Verifica se il file è già in formato corretto
                if (IsValidPcmWav(inputPath))
                {
                    Logger.Instance.Info("File già in formato PCM WAV 16kHz");
                    return inputPath;
                }

                // Crea file temporaneo per la conversione
                var tempWavPath = Path.Combine(Path.GetTempPath(),
                    $"whisper_temp_{Guid.NewGuid():N}.wav");

                Logger.Instance.Info($"Conversione audio: {inputPath} -> {tempWavPath}");

                // Prova conversione con FFmpeg se disponibile
                if (await ConvertWithFFmpeg(inputPath, tempWavPath))
                {
                    return tempWavPath;
                }

                // Se nessuna conversione funziona, usa il file originale
                Logger.Instance.Info("Impossibile convertire il file, uso formato originale");
                return inputPath;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Errore conversione audio: {ex.Message}");
                return inputPath; // Usa file originale in caso di errore
            }
        }

        // Verifica se il file è già PCM WAV 16kHz
        private bool IsValidPcmWav(string filePath)
        {
            try
            {
                using (var reader = new FileStream(filePath, FileMode.Open, FileAccess.Read))
                {
                    var buffer = new byte[44]; // Header WAV
                    reader.Read(buffer, 0, 44);

                    // Verifica signature WAV
                    if (System.Text.Encoding.ASCII.GetString(buffer, 0, 4) != "RIFF" ||
                        System.Text.Encoding.ASCII.GetString(buffer, 8, 4) != "WAVE")
                    {
                        return false;
                    }

                    // Estrai sample rate (bytes 24-27)
                    var sampleRate = BitConverter.ToInt32(buffer, 24);

                    // Estrai channels (bytes 22-23)
                    var channels = BitConverter.ToInt16(buffer, 22);

                    // Estrai bits per sample (bytes 34-35)
                    var bitsPerSample = BitConverter.ToInt16(buffer, 34);

                    Logger.Instance.Info($"File audio: {sampleRate}Hz, {channels}ch, {bitsPerSample}bit");

                    // Whisper preferisce 16kHz, mono, 16-bit
                    return sampleRate == 16000 && channels == 1 && bitsPerSample == 16;
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Info($"Impossibile verificare formato audio: {ex.Message}");
                return false;
            }
        }

        // Conversione con FFmpeg
        private async Task<bool> ConvertWithFFmpeg(string inputPath, string outputPath)
        {
            try
            {
                var ffmpegPath = FindFFmpegExecutable();
                if (string.IsNullOrEmpty(ffmpegPath))
                {
                    Logger.Instance.Info("FFmpeg non trovato nel sistema");
                    return false;
                }

                var arguments = $"-i \"{inputPath}\" -acodec pcm_s16le -ac 1 -ar 16000 \"{outputPath}\" -y";

                Logger.Instance.Info($"Esecuzione: {ffmpegPath} {arguments}");

                var result = await RunProcessAsync(ffmpegPath, arguments, 60000); // Timeout 60 secondi

                if (result.Success && File.Exists(outputPath))
                {
                    Logger.Instance.Info("Conversione FFmpeg completata");
                    return true;
                }
                else
                {
                    Logger.Instance.Info($"FFmpeg fallito: {result.Error}");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Info($"Errore conversione FFmpeg: {ex.Message}");
                return false;
            }
        }

        // Trova FFmpeg nel sistema
        private string FindFFmpegExecutable()
        {
            var possiblePaths = new[]
            {
        "ffmpeg.exe", // Nel PATH
        @"C:\ffmpeg\bin\ffmpeg.exe",
        @"C:\Program Files\ffmpeg\bin\ffmpeg.exe",
        @"C:\Program Files (x86)\ffmpeg\bin\ffmpeg.exe",
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "ffmpeg", "bin", "ffmpeg.exe")
    };

            foreach (var path in possiblePaths)
            {
                try
                {
                    if (File.Exists(path))
                    {
                        return path;
                    }

                    // Prova a eseguire per vedere se è nel PATH
                    if (path == "ffmpeg.exe")
                    {
                        var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = "ffmpeg",
                            Arguments = "-version",
                            UseShellExecute = false,
                            RedirectStandardOutput = true,
                            CreateNoWindow = true
                        });

                        if (process != null)
                        {
                            process.WaitForExit(5000); // Timeout 5 secondi
                            if (process.ExitCode == 0)
                            {
                                return "ffmpeg";
                            }
                        }
                    }
                }
                catch
                {
                    // Continua con il prossimo path
                }
            }

            return null;
        }

        // Helper per eseguire processi in modo asincrono compatibile
        private async Task<ProcessResult> RunProcessAsync(string fileName, string arguments, int timeoutMs = 30000)
        {
            try
            {
                return await Task.Run(() =>
                {
                    var processStartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = fileName,
                        Arguments = arguments,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    using (var process = System.Diagnostics.Process.Start(processStartInfo))
                    {
                        var completed = process.WaitForExit(timeoutMs);

                        var output = process.StandardOutput.ReadToEnd();
                        var error = process.StandardError.ReadToEnd();

                        if (!completed)
                        {
                            try { process.Kill(); } catch { }
                            return new ProcessResult
                            {
                                ExitCode = -1,
                                Output = output,
                                Error = "Processo terminato per timeout",
                                Success = false
                            };
                        }

                        return new ProcessResult
                        {
                            ExitCode = process.ExitCode,
                            Output = output,
                            Error = error,
                            Success = process.ExitCode == 0
                        };
                    }
                });
            }
            catch (Exception ex)
            {
                return new ProcessResult
                {
                    ExitCode = -1,
                    Output = "",
                    Error = ex.Message,
                    Success = false
                };
            }
        }

        // Classe helper per risultati processo
        private class ProcessResult
        {
            public int ExitCode { get; set; }
            public string Output { get; set; }
            public string Error { get; set; }
            public bool Success { get; set; }
        }

        // Divide il testo in segmenti temporali stimati
        private List<TextSegment> SplitIntoSegments(string transcriptionText)
        {
            var segments = new List<TextSegment>();

            if (string.IsNullOrWhiteSpace(transcriptionText))
                return segments;

            // Dividi per frasi (punto, punto esclamativo, punto interrogativo)
            var sentences = transcriptionText.Split(new char[] { '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);

            double currentTime = 0;

            foreach (var sentence in sentences)
            {
                var cleanSentence = sentence.Trim();
                if (!string.IsNullOrWhiteSpace(cleanSentence))
                {
                    // Stima durata basata su lunghezza testo (circa 150 parole/minuto)
                    var words = cleanSentence.Split(' ').Length;
                    var estimatedDuration = Math.Max(2.0, words * 0.4); // Min 2 secondi, ~0.4 sec/parola

                    segments.Add(new TextSegment
                    {
                        Text = cleanSentence,
                        StartSeconds = currentTime,
                        EndSeconds = currentTime + estimatedDuration
                    });

                    currentTime += estimatedDuration;
                }
            }

            return segments;
        }

        // Classe helper per segmenti di testo
        private class TextSegment
        {
            public string Text { get; set; }
            public double StartSeconds { get; set; }
            public double EndSeconds { get; set; }
        }

    //    // Pulizia del testo trascritto
    //    private string CleanTranscriptionText(string text)
    //    {
    //        if (string.IsNullOrWhiteSpace(text))
    //            return string.Empty;

    //        // Rimuovi caratteri di controllo e spazi multipli
    //        text = System.Text.RegularExpressions.Regex.Replace(text, @"\s+", " ");
    //        text = text.Trim();

    //        // Rimuovi pattern comuni di rumore
    //        var noisePatterns = new[]
    //        {
    //    "[음악]", "[박수]", "[웃음]", // Pattern coreani
    //    "[music]", "[applause]", "[laughter]",
    //    "♪", "♫", "🎵", "🎶"
    //};

    //        foreach (var pattern in noisePatterns)
    //        {
    //            text = text.Replace(pattern, "");
    //        }

    //        return text.Trim();
    //    }

        // Metodi helper per conversioni tempo
        private static TimeSpan SecondsToTimeSpan(double seconds)
        {
            return TimeSpan.FromSeconds(seconds);
        }

        private static double TimeSpanToSeconds(TimeSpan timeSpan)
        {
            return timeSpan.TotalSeconds;
        }

        // Formattazione tempo per logging
        private static string FormatTimeCode(double seconds)
        {
            var timeSpan = TimeSpan.FromSeconds(seconds);
            return timeSpan.ToString(@"mm\:ss\.fff");
        }

        private static string FormatTimeCode(TimeSpan timeSpan)
        {
            return timeSpan.ToString(@"mm\:ss\.fff");
        }
        //end 


        //public async Task<TranscriptionResult> OldTranscribeAudioAsync(string audioPath, TranscriptionOptions options = null)
        //{
        //    var result = new TranscriptionResult
        //    {
        //        AudioFilePath = audioPath,
        //        ProcessedAt = DateTime.Now
        //    };

        //    try
        //    {
        //        if (!File.Exists(audioPath))
        //        {
        //            result.Success = false;
        //            result.ErrorMessage = $"File audio non trovato: {audioPath}";
        //            return result;
        //        }

        //        // Usa processore personalizzato se specificate opzioni diverse
        //        var processor = options != null ? CreateCustomProcessor(options) : _processor;

        //        using var fileStream = File.OpenRead(audioPath);
        //        var segments = new List<SegmentData>();
        //        var cancellationTokenSource = new CancellationTokenSource(TimeSpan.FromMinutes(10));

        //        await foreach (var segment in processor.ProcessAsync(fileStream, cancellationTokenSource.Token))
        //        {
        //            // Filtraggio aggiuntivo per qualità del parlato
        //            if (IsLikelySpeech(segment, options))
        //            {
        //                segments.Add(segment);
        //            }
        //        }

        //        // Processa i segmenti con post-filtering
        //        foreach (var segment in segments)
        //        {
        //            var cleanedText = CleanTranscriptionText(segment.Text);
        //            if (!string.IsNullOrWhiteSpace(cleanedText))
        //            {
        //                result.Segments.Add(new TranscriptionSegment
        //                {
        //                    Id = result.Segments.Count + 1,
        //                    TimeCodeIn = segment.Start,
        //                    TimeCodeOut = segment.End,
        //                    Text = cleanedText,
        //                   // Confidence = segment.NoSpeechProbability > 0 ? (1.0f - segment.NoSpeechProbability) : 0.5f // Calcola confidenza da NoSpeechProbability
        //                });
        //            }
        //        }

        //        result.Success = true;

        //        // Cleanup processore temporaneo
        //        if (options != null && processor != _processor)
        //        {
        //            processor?.Dispose();
        //        }
        //    }
        //    catch (UnauthorizedAccessException ex)
        //    {
        //        result.Success = false;
        //        result.ErrorMessage = $"Accesso negato al file: {ex.Message}";
        //    }
        //    catch (DirectoryNotFoundException ex)
        //    {
        //        result.Success = false;
        //        result.ErrorMessage = $"Percorso non trovato: {ex.Message}";
        //    }
        //    catch (IOException ex)
        //    {
        //        result.Success = false;
        //        result.ErrorMessage = $"Errore di I/O durante la lettura del file: {ex.Message}";
        //    }
        //    catch (TaskCanceledException)
        //    {
        //        result.Success = false;
        //        result.ErrorMessage = "Timeout durante la trascrizione";
        //    }
        //    catch (Exception ex)
        //    {
        //        result.Success = false;
        //        result.ErrorMessage = $"Errore durante la trascrizione: {ex.Message}";
        //    }

        //    return result;
        //}

        // Metodo per verificare se un segmento contiene probabilmente parlato
        private bool IsLikelySpeech(SegmentData segment, TranscriptionOptions options)
        {
            var minDuration = options?.MinSegmentDuration ?? TimeSpan.FromMilliseconds(100);

            // Filtro per durata minima
            if (segment.End - segment.Start < minDuration)
                return false;

            // Verifica che ci sia del testo significativo
            var text = segment.Text?.Trim() ?? "";
            if (string.IsNullOrWhiteSpace(text) || text.Length < 2)
                return false;

            // Filtro per contenuto musicale/effetti comuni (se abilitato)
            if (options?.FilterMusicKeywords ?? true)
            {
                var textLower = text.ToLower();
                var musicKeywords = new[] { "[music]", "[sound]", "[noise]", "♪", "♫" };

                if (musicKeywords.Any(keyword => textLower.Contains(keyword)))
                    return false;
            }

            // Filtro per testo che sembra non-parlato (se abilitato)
            if (options?.FilterRepeatedNonsense ?? true)
            {
                if (IsRepeatedNonsense(text, options))
                    return false;
            }

            // Usa NoSpeechProbability se disponibile (valori alti = probabilmente non parlato)
            var noSpeechThreshold = options?.NoSpeechThreshold ?? 0.6f;
            //if (segment.NoSpeechProbability > noSpeechThreshold)
            //    return false;

            return true;
        }

        // Metodo helper per rilevare testo senza senso o ripetitivo
        private bool IsRepeatedNonsense(string text, TranscriptionOptions options)
        {
            if (string.IsNullOrWhiteSpace(text))
                return true;

            // Testo troppo corto o solo ripetizioni di caratteri
            if (text.Length < 3)
                return true;

            // Verifica ripetizioni eccessive di stesse parole
            var words = text.Split(new[] { ' ', '\t', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
                return true;

            // Se più del soglia% delle parole sono uguali, probabilmente è rumore
            if (words.Length > 2)
            {
                var uniqueWords = words.Distinct().Count();
                var repetitionRatio = (double)uniqueWords / words.Length;
                var maxRepetitionRatio = options?.MaxRepetitionRatio ?? 0.3;
                if (repetitionRatio < maxRepetitionRatio)
                    return true;
            }

            // Pattern comuni di rumore
            var noisePatterns = new[] { "uh", "um", "ah", "mm", "hmm", "uhh", "umm", "ahh" };
            var noiseCount = words.Count(w => noisePatterns.Contains(w.ToLower().Trim('.')));
            var maxNoiseRatio = options?.MaxNoiseWordsRatio ?? 0.5;
            if (words.Length > 0 && (double)noiseCount / words.Length > maxNoiseRatio)
                return true;

            return false;
        }

        // Pulizia post-trascrizione per rimuovere artefatti comuni
        private string CleanTranscriptionText(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return string.Empty;

            // Rimuovi marcatori comuni di rumore/musica
            var cleanText = text
                .Replace("[Music]", "")
                .Replace("[music]", "")
                .Replace("[Applause]", "")
                .Replace("[applause]", "")
                .Replace("[Laughter]", "")
                .Replace("[laughter]", "")
                .Replace("♪", "")
                .Replace("♫", "")
                .Trim();

            // Rimuovi ripetizioni eccessive di caratteri (es. "ahhhhh")
            cleanText = System.Text.RegularExpressions.Regex.Replace(
                cleanText,
                @"(.)\1{4,}",
                "$1$1$1"
            );

            return cleanText;
        }

        public async Task<List<TranscriptionResult>> TranscribeBatchAsync(List<string> audioPaths, IProgress<int> progress = null, TranscriptionOptions options = null)
        {
            var results = new List<TranscriptionResult>();
            var totalFiles = audioPaths.Count;
            var processed = 0;

            foreach (var audioPath in audioPaths)
            {
                var result = await TranscribeAudioAsync(audioPath, options);
                results.Add(result);

                processed++;
                progress?.Report((processed * 100) / totalFiles);
            }

            return results;
        }

        public async Task<List<SearchResult>> SearchInTranscriptionsAsync(string searchText, List<string> audioPaths, float minConfidence = 0.7f)
        {
            var searchResults = new List<SearchResult>();
            var searchWords = searchText.ToLower().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);

            foreach (var audioPath in audioPaths)
            {
                var transcription = await TranscribeAudioAsync(audioPath);

                if (!transcription.Success)
                    continue;

                var searchResult = new SearchResult
                {
                    AudioFilePath = audioPath
                };

                foreach (var segment in transcription.Segments)
                {
                    var segmentWords = segment.Text.ToLower().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    var similarity = CalculateSimilarity(searchWords, segmentWords);

                    if (similarity >= minConfidence)
                    {
                        searchResult.Matches.Add(new MatchedSegment
                        {
                            TimeCodeIn = segment.TimeCodeIn,
                            TimeCodeOut = segment.TimeCodeOut,
                            Text = segment.Text,
                            Similarity = similarity
                        });
                    }
                }

                if (searchResult.Matches.Any())
                {
                    searchResults.Add(searchResult);
                }
            }

            return searchResults;
        }

        private float CalculateSimilarity(string[] searchWords, string[] segmentWords)
        {
            if (searchWords.Length == 0 || segmentWords.Length == 0)
                return 0;

            var matchCount = 0;
            foreach (var searchWord in searchWords)
            {
                if (segmentWords.Any(w => w.Contains(searchWord) || searchWord.Contains(w)))
                    matchCount++;
            }

            return (float)matchCount / searchWords.Length;
        }

        public void Dispose()
        {
            _processor?.Dispose();
            _whisperFactory?.Dispose();
        }
    }

    // Classe per opzioni di trascrizione personalizzabili
    public class TranscriptionOptions
    {
        public string Language { get; set; } = "auto";
        public float Temperature { get; set; } = 0.0f;
        public float NoSpeechThreshold { get; set; } = 0.6f;
        public float LogProbThreshold { get; set; } = -1.0f;
        public string InitialPrompt { get; set; } = "";
        public TimeSpan MinSegmentDuration { get; set; } = TimeSpan.FromMilliseconds(100);

        // Proprietà per il filtraggio personalizzato (usate nei metodi IsLikelySpeech)
        public float MinSpeechConfidence { get; set; } = 0.3f;
        public bool FilterRepeatedNonsense { get; set; } = true;
        public bool FilterMusicKeywords { get; set; } = true;
        public double MaxRepetitionRatio { get; set; } = 0.3; // Massima percentuale di parole ripetute
        public double MaxNoiseWordsRatio { get; set; } = 0.5; // Massima percentuale di parole "rumore"
        
        public bool Translate { get; set; } = false;
        public double? MinSegmentLength { get; set; } = 0.5; // Secondi minimi per segmento
        public bool FilterNoise { get; set; } = true;
        // Preset per scenari comuni
        public static TranscriptionOptions ForNoisyAudio => new TranscriptionOptions
        {
           
            Temperature = 0.0f,
            NoSpeechThreshold = 0.7f,
            MinSegmentDuration = TimeSpan.FromMilliseconds(150),
            MinSpeechConfidence = 0.5f,
            FilterRepeatedNonsense = true,
            FilterMusicKeywords = true,
            MaxRepetitionRatio = 0.2,
            MaxNoiseWordsRatio = 0.3,
            InitialPrompt = "Trascrivi solo il parlato, ignora musica ed effetti sonori."
        };

        public static TranscriptionOptions ForMusicBackground => new TranscriptionOptions
        {
            Temperature = 0.0f,
            NoSpeechThreshold = 0.5f, // Più permissivo per catturare parlato con musica
            MinSegmentDuration = TimeSpan.FromMilliseconds(200),
            MinSpeechConfidence = 0.4f,
            FilterRepeatedNonsense = true,
            FilterMusicKeywords = true,
            MaxRepetitionRatio = 0.4, // Più permissivo per dialoghi naturali
            MaxNoiseWordsRatio = 0.6,
            InitialPrompt = "Parlato con musica di sottofondo, concentrati solo sulle voci."
        };

        public static TranscriptionOptions ForHighQuality => new TranscriptionOptions
        {
            Temperature = 0.0f,
            NoSpeechThreshold = 0.8f,
            MinSegmentDuration = TimeSpan.FromMilliseconds(100),
            MinSpeechConfidence = 0.7f,
            FilterRepeatedNonsense = true,
            FilterMusicKeywords = true,
            MaxRepetitionRatio = 0.1,
            MaxNoiseWordsRatio = 0.2,
            InitialPrompt = "Trascrizione di alta qualità, solo parlato chiaro."
        };

        public static TranscriptionOptions ForInterview => new TranscriptionOptions
        {
            Temperature = 0.1f,
            NoSpeechThreshold = 0.4f, // Più permissivo per conversazioni
            MinSegmentDuration = TimeSpan.FromMilliseconds(50),
            MinSpeechConfidence = 0.3f,
            FilterRepeatedNonsense = false, // Permette alcune ripetizioni naturali in conversazioni
            FilterMusicKeywords = true,
            MaxRepetitionRatio = 0.5,
            MaxNoiseWordsRatio = 0.7,
            InitialPrompt = "Intervista o conversazione tra più persone."
        };

        // Preset conservativo per casi dubbi
        public static TranscriptionOptions Conservative => new TranscriptionOptions
        {
            Temperature = 0.0f,
            NoSpeechThreshold = 0.6f,
            MinSegmentDuration = TimeSpan.FromMilliseconds(100),
            MinSpeechConfidence = 0.4f,
            FilterRepeatedNonsense = true,
            FilterMusicKeywords = true,
            MaxRepetitionRatio = 0.3,
            MaxNoiseWordsRatio = 0.5,
            InitialPrompt = ""
        };
    }
}