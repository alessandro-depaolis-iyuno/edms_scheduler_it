using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Threading;
using System.Web;
using Whisper.net.Ggml;
using Whisper.net;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class WhisperAudioSearchService : IAudioSearchService
    {
        private readonly string _whisperModelPath;
        private readonly string _tempPath;
        private readonly Dictionary<string, GgmlType> _modelSizes;
        private readonly HttpClient _httpClient;

        // Dizionario per mappare le lingue ai codici Whisper
        private readonly Dictionary<string, string> _languageMapping = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "it", "it" },            // Italiano
            { "italian", "it" },       // Italiano (nome alternativo)
            { "en", "en" },            // Inglese
            { "en-us", "en" },         // Inglese (US)
            { "english", "en" },       // Inglese (nome alternativo)
            { "fr", "fr" },            // Francese
            { "fr-fr", "fr" },         // Francese (Francia)
            { "french", "fr" },        // Francese (nome alternativo)
            { "de", "de" },            // Tedesco
            { "de-de", "de" },         // Tedesco (Germania)
            { "german", "de" },        // Tedesco (nome alternativo)
            { "es", "es" },            // Spagnolo
            { "es-es", "es" },         // Spagnolo (Spagna)
            { "spanish", "es" }        // Spagnolo (nome alternativo)
        };

        public WhisperAudioSearchService(string whisperModelPath)
        {
            _whisperModelPath = whisperModelPath;
            _tempPath = Path.Combine(Path.GetTempPath(), "AudioSearch");
            _httpClient = new HttpClient();

            // Modelli disponibili per Whisper
            _modelSizes = new Dictionary<string, GgmlType>
            {
                { "ggml-tiny.bin", GgmlType.Tiny },
                { "ggml-base.bin", GgmlType.Base },
                { "ggml-small.bin", GgmlType.Small },
                { "ggml-medium.bin", GgmlType.Medium },
                //{ "ggml-large.bin", GgmlType.Large }
            };

            // Crea la directory temporanea se non esiste
            if (!Directory.Exists(_tempPath))
            {
                Directory.CreateDirectory(_tempPath);
            }
        }
        public async Task<bool> DownloadModelAsync(string modelPath)
        {
            try
            {
                // Crea la directory se necessario
                string modelDir = Path.GetDirectoryName(modelPath);
                if (!Directory.Exists(modelDir))
                {
                    Directory.CreateDirectory(modelDir);
                }

                // Ottieni l'URL del modello
                string fileName = Path.GetFileName(modelPath);
                GgmlType modelType = GgmlType.Base; // Default

                // Determina il tipo di modello in base al nome del file
                if (fileName.Contains("tiny")) modelType = GgmlType.Tiny;
                else if (fileName.Contains("base")) modelType = GgmlType.Base;
                else if (fileName.Contains("small")) modelType = GgmlType.Small;
                else if (fileName.Contains("medium")) modelType = GgmlType.Medium;
                // else if (fileName.Contains("large")) modelType = GgmlType.Large;

                string modelUrl = GetModelUrl(modelType);

                // Scarica il modello
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(10); // I modelli più grandi richiedono più tempo

                    using (var response = await client.GetAsync(modelUrl, HttpCompletionOption.ResponseHeadersRead))
                    {
                        response.EnsureSuccessStatusCode();
                        using (var fileStream = new FileStream(modelPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            await response.Content.CopyToAsync(fileStream);
                        }
                    }
                }

                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Errore nel download del modello: {ex.Message}");
                return false;
            }
        }
        private string NormalizeLanguageCode(string language)
        {
            if (string.IsNullOrEmpty(language))
                return "auto"; // Auto-detection

            // Se la lingua è già un codice valido, restituiscilo
            if (_languageMapping.TryGetValue(language.ToLowerInvariant(), out string normalizedCode))
                return normalizedCode;

            // Se non troviamo una corrispondenza, usiamo auto-detection
            return "auto";
        }
        public async Task<List<SearchResultModel>> SearchPhraseInProToolsFiles(string folderPath, string phrase, string language = "it")
        {
            //var results = new List<SearchResultModel>();
            //var proToolsFiles = FindProToolsAudioFiles(folderPath);

            //foreach (var file in proToolsFiles)
            //{
            //    var searchResult = new SearchResultModel
            //    {
            //        FileName = Path.GetFileName(file),
            //        FilePath = file
            //    };

            //    try
            //    {
            //        var occurrences = await SearchPhraseInAudioFile(file, phrase, language);
            //        if (occurrences.Any())
            //        {
            //            searchResult.Occurrences = occurrences;
            //            results.Add(searchResult);
            //        }
            //    }
            //    catch (Exception ex)
            //    {
            //        // Log dell'errore
            //        System.Diagnostics.Debug.WriteLine($"Errore nell'analisi del file {file}: {ex.Message}");
            //    }
            //}

            //return results;
            Logger.Instance.Info($"[ENTER] WhisperAudioSearchService.SearchPhraseInProToolsFiles");
            Logger.Instance.Info($"Parameters - FolderPath: {folderPath}, Phrase: {phrase}, Language: {language}");

            var results = new List<SearchResultModel>();

            try
            {
                Logger.Instance.Info("Finding audio files...");
                var proToolsFiles = FindProToolsAudioFiles(folderPath);
                Logger.Instance.Info($"Found {proToolsFiles.Count} audio files");

                if (!proToolsFiles.Any())
                {
                    Logger.Instance.Error("No audio files found in the specified folder");
                    return results;
                }

                // Log dei primi 5 file trovati
                for (int i = 0; i < Math.Min(5, proToolsFiles.Count); i++)
                {
                    Logger.Instance.Info($"Audio file {i + 1}: {proToolsFiles[i]}");
                }

                foreach (var file in proToolsFiles)
                {
                    Logger.Instance.Info($"Processing file: {Path.GetFileName(file)}");

                    var searchResult = new SearchResultModel
                    {
                        FileName = Path.GetFileName(file),
                        FilePath = file
                    };

                    try
                    {
                        Logger.Instance.Info($"Searching phrase in file: {file}");
                        var occurrences = await SearchPhraseInAudioFile(file, phrase, language);
                        Logger.Instance.Info($"Found {occurrences.Count} occurrences in {Path.GetFileName(file)}");

                        if (occurrences.Any())
                        {
                            searchResult.Occurrences = occurrences;
                            results.Add(searchResult);
                            Logger.Instance.Info($"Added result for file: {Path.GetFileName(file)}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Instance.Error($"Error analyzing file {file}: {ex.Message}");
                        Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                        System.Diagnostics.Debug.WriteLine($"Errore nell'analisi del file {file}: {ex.Message}");
                    }
                }

                Logger.Instance.Info($"[EXIT] SearchPhraseInProToolsFiles - Returning {results.Count} results");
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"[ERROR] SearchPhraseInProToolsFiles: {ex.Message}");
                Logger.Instance.Error($"Exception type: {ex.GetType().FullName}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                throw;
            }

            return results;
        }

        private async Task<List<AudioOccurrence>> SearchPhraseInAudioFile(string filePath, string phrase, string language)
        {
            var occurrences = new List<AudioOccurrence>();

            // Converti il codice lingua nel formato richiesto da Whisper
            string whisperLanguage = NormalizeLanguageCode(language);

            try
            {
                // Ottieni il tipo di modello basato sul file
                var modelType = GetModelType();
                Logger.Instance.Info($"EnsureModelExists");

                // Ottieni il modello Whisper (scaricalo se necessario)
                await EnsureModelExists();

                // Trascrivi l'audio utilizzando Whisper.NET
                var segments = await TranscribeAudioWithWhisper(filePath, whisperLanguage);

                // Cerca la frase nei segmenti trascritti
                var matchedSegments = FindPhraseInSegments(segments, phrase);

                // Converti i segmenti trovati in AudioOccurrence
                foreach (var segment in matchedSegments)
                {
                    occurrences.Add(new AudioOccurrence
                    {
                        StartTime = segment.Start,
                        EndTime = segment.End,
                        Text = segment.Text,
                        Confidence = segment.Confidence
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Errore nella ricerca della frase: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Errore nella ricerca della frase: {ex.Message}");
                throw;
            }

            return occurrences;
        }

        //private string NormalizeLanguageCode(string language)
        //{
        //    if (string.IsNullOrEmpty(language))
        //        return "auto"; // Auto-detection

        //    // Se la lingua è già un codice valido, restituiscilo
        //    if (_languageMapping.TryGetValue(language.ToLowerInvariant(), out string normalizedCode))
        //        return normalizedCode;

        //    // Se non troviamo una corrispondenza, usiamo auto-detection
        //    return "auto";
        //}

        private GgmlType GetModelType()
        {
            string fileName = Path.GetFileName(_whisperModelPath);
            Logger.Instance.Info($"GetModelType {fileName}");

            if (_modelSizes.TryGetValue(fileName, out GgmlType type))
            {
                Logger.Instance.Info($"GetModelType {type.GetType().FullName}");

                return type;
            }

            // Default al modello Base se non riconosciuto
            return GgmlType.Base;
        }

        private async Task EnsureModelExists()
        {
            Logger.Instance.Info($"EnsureModelExists start: {_whisperModelPath}");
            try
            {
                // Verifica se il modello esiste
                if (!File.Exists(_whisperModelPath))
                {
                    // Crea la directory per il modello se non esiste
                    string modelDir = Path.GetDirectoryName(_whisperModelPath);
                    if (!Directory.Exists(modelDir))
                    {
                        Logger.Instance.Info($"EnsureModelExists not exist: {_whisperModelPath}");

                        Directory.CreateDirectory(modelDir);
                    }

                    // Scarica il modello
                    GgmlType modelType = GetModelType();
                    Logger.Instance.Info($"EnsureModelExists modelType: ");

                    string modelUrl = GetModelUrl(modelType);
                    Logger.Instance.Info($"EnsureModelExists GetModelUrl: {modelUrl} ");

                    using (var response = await _httpClient.GetAsync(modelUrl, HttpCompletionOption.ResponseHeadersRead))
                    {
                        response.EnsureSuccessStatusCode();
                        using (var stream = await response.Content.ReadAsStreamAsync())
                        using (var fileStream = new FileStream(_whisperModelPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            await stream.CopyToAsync(fileStream);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"EnsureModelExists Unexpected error during search: {ex.Message}");
                Logger.Instance.Error($"EnsureModelExists Stack trace: {ex.StackTrace}");
                throw;
            }

        }

        private string GetModelUrl(GgmlType modelType)
        {
            string baseUrl = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/";

            switch (modelType)
            {
                case GgmlType.Tiny:
                    return baseUrl + "ggml-tiny.bin";
                case GgmlType.Base:
                    return baseUrl + "ggml-base.bin";
                case GgmlType.Small:
                    return baseUrl + "ggml-small.bin";
                case GgmlType.Medium:
                    return baseUrl + "ggml-medium.bin";
                //case GgmlType.Large:
                //    return baseUrl + "ggml-large.bin";
                default:
                    return baseUrl + "ggml-base.bin";
            }
        }

        private class SegmentResult
        {
            public TimeSpan Start { get; set; }
            public TimeSpan End { get; set; }
            public string Text { get; set; }
            public double Confidence { get; set; }
        }

        private async Task<List<SegmentResult>> TranscribeAudioWithWhisper(string audioFile, string language)
        {
            var segments = new List<SegmentResult>();

            // Verifica che il file audio esista
            if (!File.Exists(audioFile))
            {
                throw new FileNotFoundException($"File audio non trovato: {audioFile}");
            }

            // Converti il file audio in PCM WAV a 16kHz se necessario
            string wavFile = await ConvertToPcmWavIfNeeded(audioFile);

            try
            {
                // Carica il file audio come bytes
                byte[] audioData = File.ReadAllBytes(wavFile);

                // Verifica che il modello Whisper esista
                if (!File.Exists(_whisperModelPath))
                {
                    throw new FileNotFoundException($"Modello Whisper non trovato: {_whisperModelPath}");
                }

                // Usa Whisper.NET per la trascrizione
                using (var whisperFactory = WhisperFactory.FromPath(_whisperModelPath))
                {
                    using (var processor = whisperFactory.CreateBuilder()
                        .WithLanguage(language)
                        //.WithoutTranslation() 
                        .WithPrintTimestamps(true)
                        //.WithPrintSpecial(false)
                        // .WithSingleSegment(false)
                        .Build())
                    {
                        using (var audioStream = new MemoryStream(audioData))
                        {
                            var result = await processor.ProcessAsync(audioStream, CancellationToken.None).ToListAsync();

                            // Converti i segmenti in SegmentResult
                            foreach (var segment in result)
                            {
                                segments.Add(new SegmentResult
                                {
                                    Start = segment.Start,
                                    End = segment.End,
                                    Text = segment.Text,
                                    Confidence = 0.9
                                });
                            }
                        }
                    }
                }
            }
            finally
            {
                // Se abbiamo creato un file temporaneo, lo eliminiamo
                if (wavFile != audioFile && File.Exists(wavFile))
                {
                    try
                    {
                        File.Delete(wavFile);
                    }
                    catch (Exception ex)
                    {
                        System.Diagnostics.Debug.WriteLine($"Errore nell'eliminazione del file temporaneo: {ex.Message}");
                    }
                }
            }

            return segments;
        }

        private async Task<string> ConvertToPcmWavIfNeeded(string audioFile)
        {
            // Estendiamo i formati supportati convertendo in WAV quando necessario
            string extension = Path.GetExtension(audioFile).ToLowerInvariant();

            // Se è già un WAV, controlliamo se è nel formato corretto
            if (extension == ".wav")
            {
                try
                {
                    using (var reader = new WaveFileReader(audioFile))
                    {
                        // Verifica se il formato è PCM a 16kHz mono o stereo
                        if (reader.WaveFormat.SampleRate == 16000 &&
                            reader.WaveFormat.Encoding == WaveFormatEncoding.Pcm &&
                            (reader.WaveFormat.Channels == 1 || reader.WaveFormat.Channels == 2))
                        {
                            // Il file è già nel formato corretto
                            return audioFile;
                        }
                    }
                }
                catch
                {
                    // Se c'è un errore nella lettura del WAV, lo convertiamo
                }
            }

            // Genera un nome file temporaneo
            string tempFile = Path.Combine(_tempPath, $"{Guid.NewGuid()}.wav");

            try
            {
                // Converti il file utilizzando NAudio
                using (var reader = new MediaFoundationReader(audioFile))
                {
                    // Crea un nuovo formato WAV: 16kHz, 16-bit, mono
                    var newFormat = new WaveFormat(16000, 16, 1);

                    // Utilizza resampler per convertire al nuovo formato
                    using (var resampler = new MediaFoundationResampler(reader, newFormat))
                    {
                        // Imposta la qualità del resampling (0 = veloce ma bassa qualità, 60 = alta qualità ma lento)
                        resampler.ResamplerQuality = 40;

                        // Scrivi il file WAV a 16kHz
                        WaveFileWriter.CreateWaveFile(tempFile, resampler);
                    }
                }

                return tempFile;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Errore nella conversione audio: {ex.Message}");
                throw;
            }
        }

        private List<SegmentResult> FindPhraseInSegments(List<SegmentResult> segments, string phrase)
        {
            var results = new List<SegmentResult>();
            string phrasePattern = Regex.Escape(phrase);

            // Cerca la frase in ogni segmento (corrispondenza esatta case-insensitive)
            foreach (var segment in segments)
            {
                if (Regex.IsMatch(segment.Text, phrasePattern, RegexOptions.IgnoreCase))
                {
                    // Evidenzia la frase trovata nel testo del segmento
                    string highlightedText = Regex.Replace(
                        segment.Text,
                        phrasePattern,
                        match => $"<strong>{match.Value}</strong>",
                        RegexOptions.IgnoreCase
                    );

                    var matchedSegment = new SegmentResult
                    {
                        Start = segment.Start,
                        End = segment.End,
                        Text = highlightedText,
                        Confidence = segment.Confidence
                    };

                    results.Add(matchedSegment);
                }
            }

            // Se non troviamo corrispondenze esatte, cerchiamo corrispondenze parziali
            if (!results.Any())
            {
                string[] phraseWords = phrase.ToLower().Split(new[] { ' ', ',', '.', '!', '?' }, StringSplitOptions.RemoveEmptyEntries);

                if (phraseWords.Length > 1)
                {
                    foreach (var segment in segments)
                    {
                        // Conta quante parole della frase sono presenti nel segmento
                        int matchedWords = phraseWords.Count(word =>
                            Regex.IsMatch(segment.Text.ToLower(), $"\\b{Regex.Escape(word)}\\b", RegexOptions.IgnoreCase));

                        // Se almeno la metà delle parole corrisponde, considera questo un risultato
                        if (matchedWords >= phraseWords.Length / 2)
                        {
                            // Evidenzia le parole trovate nel testo del segmento
                            string highlightedText = segment.Text;
                            foreach (string word in phraseWords)
                            {
                                highlightedText = Regex.Replace(
                                    highlightedText,
                                    $"\\b{Regex.Escape(word)}\\b",
                                    match => $"<strong>{match.Value}</strong>",
                                    RegexOptions.IgnoreCase
                                );
                            }

                            // Aggiungi il segmento con una confidenza proporzionale al numero di parole corrispondenti
                            var matchedSegment = new SegmentResult
                            {
                                Start = segment.Start,
                                End = segment.End,
                                Text = highlightedText,
                                Confidence = (double)matchedWords / phraseWords.Length * segment.Confidence
                            };

                            results.Add(matchedSegment);
                        }
                    }
                }
            }

            return results;
        }

        //public byte[] ExtractAudioSegment(string filePath, int startTimeMs, int endTimeMs)
        //{
        //    // Calcola i timestamp in secondi
        //    double startSec = startTimeMs / 1000.0;
        //    double endSec = endTimeMs / 1000.0;
        //    double durationSec = endSec - startSec;

        //    try
        //    {
        //        // Usa NAudio per estrarre il segmento audio
        //        using (var reader = new AudioFileReader(filePath))
        //        {
        //            // Posiziona il lettore al punto di partenza
        //            reader.CurrentTime = TimeSpan.FromMilliseconds(startTimeMs);

        //            // Calcola quanti byte leggere
        //            var bytesPerSecond = reader.WaveFormat.AverageBytesPerSecond;
        //            var bytesToRead = (int)(bytesPerSecond * durationSec);

        //            // Leggi il segmento audio
        //            var buffer = new byte[bytesToRead];
        //            int bytesRead = reader.Read(buffer, 0, bytesToRead);

        //            // Crea un nuovo file WAV in memoria
        //            using (var memoryStream = new MemoryStream())
        //            {
        //                using (var writer = new WaveFileWriter(memoryStream, reader.WaveFormat))
        //                {
        //                    writer.Write(buffer, 0, bytesRead);
        //                    writer.Flush();
        //                }

        //                return memoryStream.ToArray();
        //            }
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        System.Diagnostics.Debug.WriteLine($"Errore nell'estrazione del segmento audio: {ex.Message}");
        //        throw;
        //    }
        //}
        public byte[] ExtractAudioSegment(string filePath, int startTimeMs, int endTimeMs)
        {
            try
            {
                // Verifica che il file esista
                if (!File.Exists(filePath))
                {
                    Logger.Instance.Error($"Il file {filePath} non esiste");
                    throw new FileNotFoundException($"Il file audio {filePath} non è stato trovato");
                }

                // Determina l'estensione del file
                var extension = Path.GetExtension(filePath).ToLowerInvariant();

                // Verifica formati supportati
                if (!IsFormatSupported(extension))
                {
                    Logger.Instance.Warn($"Formato file {extension} potrebbe non essere supportato da NAudio");
                }

                // Usa MediaFoundationReader come alternativa più robusta
                try
                {
                    using (var reader = new MediaFoundationReader(filePath))
                    {
                        return ExtractAudioSegmentUsingReader(reader, startTimeMs, endTimeMs);
                    }
                }
                catch (Exception mediaFoundationEx)
                {
                    Logger.Instance.Warn($"MediaFoundationReader ha fallito: {mediaFoundationEx.Message}, tentativo con AudioFileReader");

                    // Fallback ad AudioFileReader
                    try
                    {
                        using (var reader = new AudioFileReader(filePath))
                        {
                            return ExtractAudioSegmentUsingReader(reader, startTimeMs, endTimeMs);
                        }
                    }
                    catch (Exception audioFileReaderEx)
                    {
                        Logger.Instance.Warn($"AudioFileReader ha fallito: {audioFileReaderEx.Message}, tentativo con WaveFileReader");

                        // Ultimo tentativo con WaveFileReader per file WAV
                        if (extension == ".wav")
                        {
                            using (var reader = new WaveFileReader(filePath))
                            {
                                return ExtractAudioSegmentUsingReader(reader, startTimeMs, endTimeMs);
                            }
                        }

                        // Se arriviamo qui, rilanciamo l'eccezione
                        Logger.Instance.Error($"Tutti i tentativi di lettura del file audio {filePath} sono falliti");
                        throw new InvalidOperationException(
                            $"Impossibile leggere il file audio. MediaFoundation: {mediaFoundationEx.Message}, AudioFileReader: {audioFileReaderEx.Message}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Errore durante l'estrazione del segmento audio {ex.Message}");
                Logger.Instance.Error($"Errore durante l'estrazione del segmento audio da {filePath}");
                throw;
            }
        }

        private bool IsFormatSupported(string extension)
        {
            var supportedFormats = new[] { ".wav", ".mp3", ".wma", ".aiff", ".m4a" };
            return supportedFormats.Contains(extension);
        }

        private byte[] ExtractAudioSegmentUsingReader(WaveStream reader, int startTimeMs, int endTimeMs)
        {
            // Calcola le posizioni in byte
            var startPosition = (long)(startTimeMs * reader.WaveFormat.AverageBytesPerSecond / 1000.0);
            var endPosition = (long)(endTimeMs * reader.WaveFormat.AverageBytesPerSecond / 1000.0);

            // Assicurati che la posizione di inizio sia divisibile per il BlockAlign
            startPosition = startPosition - (startPosition % reader.WaveFormat.BlockAlign);

            // Calcola la lunghezza del segmento
            var length = endPosition - startPosition;

            // Assicurati che la lunghezza sia positiva
            if (length <= 0)
            {
                throw new ArgumentException("La posizione di fine deve essere maggiore della posizione di inizio");
            }

            // Crea il buffer per il segmento audio
            var buffer = new byte[length];

            // Imposta la posizione di lettura
            reader.Position = startPosition;

            // Leggi i dati nel buffer
            int bytesRead = 0;
            int totalBytesRead = 0;

            while (totalBytesRead < length && (bytesRead = reader.Read(buffer, totalBytesRead, (int)Math.Min(length - totalBytesRead, 4096))) > 0)
            {
                totalBytesRead += bytesRead;
            }

            // Ridimensiona il buffer se non abbiamo letto tutti i byte previsti
            if (totalBytesRead < length)
            {
                Array.Resize(ref buffer, totalBytesRead);
            }

            return buffer;
        }
        private List<string> FindProToolsAudioFiles(string folderPath)
        {
            // Estensioni comuni per i file audio di Pro Tools
            var audioExtensions = new[] { ".wav", ".aif", ".aiff", ".mp3", ".m4a" };

            // Cerca tutti i file con estensioni audio in modo ricorsivo
            return Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories)
                .Where(f => audioExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();
        }
    }
}
