using Microsoft.CognitiveServices.Speech.Audio;
using Microsoft.CognitiveServices.Speech;
using NAudio.Wave;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Web;
using System.Net.Http;
using Whisper.net.Ggml;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class AudioSearchService : IAudioSearchService
    {
        private readonly SpeechConfig _speechConfig;

        public AudioSearchService(string speechApiKey, string speechRegion)
        {
            _speechConfig = SpeechConfig.FromSubscription(speechApiKey, speechRegion);
            _speechConfig.SpeechRecognitionLanguage = "it-IT"; // Configurabile in base alla lingua
        }
        // Nuovo metodo da aggiungere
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
                //else if (fileName.Contains("large")) modelType = GgmlType.Large;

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

        // Assicurati che il metodo GetModelUrl esista (dovrebbe già essere presente)
        private string GetModelUrl(GgmlType modelType)
        {
            string baseUrl = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/";

            switch (modelType)
            {
               // case GgmlType.Tiny: return baseUrl + "ggml-tiny.bin";
               // case GgmlType.Base: return baseUrl + "ggml-base.bin";
               // case GgmlType.Small: return baseUrl + "ggml-small.bin";
               // case GgmlType.Medium: return baseUrl + "ggml-medium.bin";
               //// case GgmlType.Large: return baseUrl + "ggml-large.bin";
                default: return baseUrl + " ggml -medium.bin"; //ggml -large-v3-turbo-q8_0.bin";
            }
        }
        public async Task<List<SearchResultModel>> SearchPhraseInProToolsFiles(string folderPath, string phrase, string language = "it")
        {
            Logger.Instance.Info($"=====START SearchPhraseInProToolsFiles =====");
            var results = new List<SearchResultModel>();
            try
            {
                Logger.Instance.Info($"===== FindProToolsAudioFiles =====");

                var proToolsFiles = FindProToolsAudioFiles(folderPath);

                foreach (var file in proToolsFiles)
                {
                    Logger.Instance.Info($"SearchPhraseInProToolsFiles processing file {file}");
                    var searchResult = new SearchResultModel
                    {
                        FileName = Path.GetFileName(file),
                        FilePath = file
                    };

                    try
                    {
                        var occurrences = await SearchPhraseInAudioFile(file, phrase);
                        if (occurrences.Any())
                        {
                            searchResult.Occurrences = occurrences;
                            results.Add(searchResult);
                        }
                    }
                    catch (Exception ex)
                    {
                        // Log dell'errore
                        Logger.Instance.Error($"Errore nell'analisi del file {file}: {ex.Message}");
                    }
                }
            }
            catch (Exception)
            {

                throw;
            }
            

            return results;
        }

        private async Task<List<AudioOccurrence>> SearchPhraseInAudioFile(string filePath, string phrase)
        {
            Logger.Instance.Info($"SearchPhraseInAudioFile {filePath} phrase {filePath}");
            var occurrences = new List<AudioOccurrence>();
            string transcription = await TranscribeAudioFile(filePath);

            // Cerca tutte le occorrenze della frase nella trascrizione
            // Utilizziamo una regex case-insensitive
            var pattern = Regex.Escape(phrase);
            var matches = Regex.Matches(transcription, pattern, RegexOptions.IgnoreCase);

            foreach (Match match in matches)
            {
                // Qui dovremmo mappare la posizione del testo con il timestamp nell'audio
                // Questo è approssimativo e richiede un'analisi più dettagliata
                // Utilizziamo la posizione relativa nel testo
                double relativePosition = (double)match.Index / transcription.Length;

                var audioInfo = GetAudioFileInfo(filePath);
                var startTime = TimeSpan.FromSeconds(audioInfo.TotalSeconds * relativePosition);
                var endTime = TimeSpan.FromSeconds(startTime.TotalSeconds + 5); // Aggiunge 5 secondi per catturare il contesto

                // Estrae il contesto (testo intorno alla frase)
                int contextStart = Math.Max(0, match.Index - 50);
                int contextLength = Math.Min(transcription.Length - contextStart, match.Index + match.Length + 50 - contextStart);
                string context = transcription.Substring(contextStart, contextLength);

                occurrences.Add(new AudioOccurrence
                {
                    StartTime = startTime,
                    EndTime = endTime,
                    Context = context,
                    Confidence = 0.85 // Valore simulato, idealmente ottenuto dal riconoscimento vocale
                });
            }

            return occurrences;
        }

        private async Task<string> TranscribeAudioFile(string filePath)
        {
            var transcriptionBuilder = new System.Text.StringBuilder();
            try
            {
                // Configurazione per la trascrizione dell'audio
                Logger.Instance.Error($"TranscribeAudioFile Configurazione per la trascrizione dell'audio");

                var audioInput = AudioConfig.FromWavFileInput(filePath);
                var recognizer = new SpeechRecognizer(_speechConfig, audioInput);


                // Inizia il riconoscimento continuo
                var recognitionResult = await recognizer.RecognizeOnceAsync();

                // Verifica lo stato del riconoscimento
                if (recognitionResult.Reason == ResultReason.RecognizedSpeech)
                {
                    transcriptionBuilder.Append(recognitionResult.Text);
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"TranscribeAudioFile Errore nella ricerca della frase: {ex.Message}");

                //throw;
            }
           

            return transcriptionBuilder.ToString();
        }

        private TimeSpan GetAudioFileInfo(string filePath)
        {
            var audioFile = new AudioFileReader(filePath);
            return (audioFile.TotalTime);
        }

        public byte[] ExtractAudioSegment(string filePath, int startTimeMs, int endTimeMs)
        {
            var reader = new AudioFileReader(filePath);

            // Posiziona il lettore al punto di partenza
            reader.CurrentTime = TimeSpan.FromMilliseconds(startTimeMs);

            // Calcola quanti byte leggere
            var bytesPerSecond = reader.WaveFormat.AverageBytesPerSecond;
            var durationSeconds = (endTimeMs - startTimeMs) / 1000.0;
            var bytesToRead = (int)(bytesPerSecond * durationSeconds);

            // Leggi il segmento audio
            var buffer = new byte[bytesToRead];
            int bytesRead = reader.Read(buffer, 0, bytesToRead);

            // Crea un nuovo file WAV in memoria
            var memoryStream = new MemoryStream();
            var writer = new WaveFileWriter(memoryStream, reader.WaveFormat);
            writer.Write(buffer, 0, bytesRead);
            writer.Flush();

            return memoryStream.ToArray();
        }

        private List<string> FindProToolsAudioFiles(string folderPath)
        {
            // Estensioni comuni per i file audio di Pro Tools
            var audioExtensions = new[] { ".wav", ".aif", ".aiff", ".mp3", ".m4a" };
            // Cerca tutti i file con estensioni audio in modo ricorsivo
            var retval = Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories)
                .Where(f => audioExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();
            Logger.Instance.Info($"FindProToolsAudioFiles found {retval.Count()} files");
            return retval;
            //return Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories)
            //    .Where(f => audioExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
            //    .ToList();
        }
    }
}
