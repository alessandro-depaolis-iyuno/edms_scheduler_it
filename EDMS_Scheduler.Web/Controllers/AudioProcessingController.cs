using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
 
using Newtonsoft.Json;
using EDMS_Scheduler.Web.Infrastructure;
using EDMS_Scheduler.Web.Models;
using System.Web.Mvc;
using System.Web;
using System.Configuration;
using System.IO.Compression;
using System.Web.Hosting;

namespace EDMS_Scheduler.Web.Controllers
{
    public class AudioProcessingController : Controller
    {
        private readonly IVideoAudioService _videoAudioService;
        private readonly ITranscriptionService _transcriptionService;

        public AudioProcessingController()
        {
            //_videoAudioService = new VideoAudioService();
            //var modelPath =  ConfigurationManager.AppSettings["WhisperModelPath"];
            //_transcriptionService = new TranscriptionService(modelPath);
            _videoAudioService = new VideoAudioService();
    
            var modelFolder = ConfigurationManager.AppSettings["WhisperModelPath"] ?? "~/Models";
            var modelFileName = ConfigurationManager.AppSettings["WhisperModelFile"] ?? "ggml-medium.bin";// "ggml-large-v3-turbo-q8_0.bin";//" ggml -medium.bin";
            var relativePath = ConfigurationManager.AppSettings["WhisperModelPath"] ?? "~/Models";
            var modelPath =  HostingEnvironment.MapPath(Path.Combine(relativePath, modelFileName));//Server.MapPath(Path.Combine(modelFolder, modelFileName));

            _transcriptionService = new TranscriptionService(modelPath);
        }

        // GET: AudioProcessing/Index
        public ActionResult Index()
        {
            var model = GetOrCreateSessionModel();
            return View(model);
        }

        // POST: AudioProcessing/LoadVideos
        [HttpPost]
        public async Task<ActionResult> LoadVideos(string folderPath)
        {
            var model = GetOrCreateSessionModel();

            try
            {
                if (string.IsNullOrWhiteSpace(folderPath) || !Directory.Exists(folderPath))
                {
                    return Json(new { success = false, message = "Percorso cartella non valido" });
                }

                model.SourceFolder = folderPath;
                model.VideoFiles = await _videoAudioService.GetVideoFilesAsync(folderPath);
                model.CurrentStep = 1;

                SaveSessionModel(model);

                return Json(new
                {
                    success = true,
                    videoCount = model.VideoFiles.Count,
                    videos = model.VideoFiles.Select(v => new {
                        fileName = v.FileName,
                        filePath = v.FilePath,
                        fileSize = FormatFileSize(v.FileSize),
                        duration = v.Duration.ToString(@"hh\:mm\:ss"),
                        isSelected = v.IsSelected
                    })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: AudioProcessing/ExtractAudio
        [HttpPost]
        public async Task<ActionResult> ExtractAudio(List<string> selectedVideos)
        {
            var model = GetOrCreateSessionModel();

            try
            {
                if (selectedVideos == null || !selectedVideos.Any())
                {
                    return Json(new { success = false, message = "Nessun video selezionato" });
                }

                var outputFolder = Path.Combine(model.SourceFolder, "ExtractedAudio");

                var progress = new Progress<int>(percent => {
                    // Qui potresti implementare SignalR per aggiornamenti real-time
                });

                model.ExtractionResults = await _videoAudioService.ExtractAudioBatchAsync(selectedVideos, outputFolder, progress);
                model.CurrentStep = 2;

                SaveSessionModel(model);

                return Json(new
                {
                    success = true,
                    successCount = model.ExtractionResults.Count(r => r.Success),
                    failureCount = model.ExtractionResults.Count(r => !r.Success),
                    results = model.ExtractionResults.Select(r => new {
                        sourceVideo = Path.GetFileName(r.SourceVideoPath),
                        outputAudio = r.Success ? Path.GetFileName(r.OutputAudioPath) : null,
                        success = r.Success,
                        error = r.ErrorMessage,
                        processingTime = r.ProcessingTime.TotalSeconds
                    })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // POST: AudioProcessing/Transcribe
        [HttpPost]
        public async Task<ActionResult> Transcribe(string transcriptionMode = "default")
        {
            var model = GetOrCreateSessionModel();
            try
            {
                var audioFiles = model.ExtractionResults
                    .Where(r => r.Success)
                    .Select(r => r.OutputAudioPath)
                    .ToList();

                if (!audioFiles.Any())
                {
                    return Json(new { success = false, message = "Nessun file audio da trascrivere" });
                }

                var progress = new Progress<int>(percent => {
                    // Aggiornamenti progress
                });

                // Usa le opzioni specificate nella richiesta
                var options =  GetDefaultOptionsBasedOnContent(audioFiles);

                model.TranscriptionResults = await _transcriptionService.TranscribeBatchAsync(audioFiles, progress, options);
                model.CurrentStep = 3;
                SaveSessionModel(model);

                await SaveTranscriptionsAsync(model.TranscriptionResults);

                return Json(new
                {
                    success = true,
                    transcriptionCount = model.TranscriptionResults.Count,
                    results = model.TranscriptionResults.Select(t => new {
                        audioFile = Path.GetFileName(t.AudioFilePath),
                        success = t.Success,
                        segmentCount = t.Segments.Count,
                        error = t.ErrorMessage,
                        segments = t.Segments
                    })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        private TranscriptionOptions GetDefaultOptionsBasedOnContent(List<string> audioFiles)
        {
            // Analisi euristica basata sui nomi dei file o altre caratteristiche
            var hasVideoSource = audioFiles.Any(f =>
                Path.GetFileName(f).ToLower().Contains("video") ||
                Path.GetFileName(f).ToLower().Contains("film") ||
                Path.GetFileName(f).ToLower().Contains("movie"));

            if (hasVideoSource)
            {
                // Probabilmente ha musica/effetti
                return TranscriptionOptions.ForMusicBackground;
            }

            // Default per audio pulito
            return new TranscriptionOptions
            {
                Temperature = 0.0f,
                NoSpeechThreshold = 0.6f,
                MinSpeechConfidence = 0.4f
            };
        }

        // **CLASSE REQUEST PER OPZIONE 2**
        public class TranscriptionRequest
        {
            public TranscriptionOptions Options { get; set; }
            public string Mode { get; set; }
        }
        // POST: AudioProcessing/Search
        [HttpPost]
        public async Task<ActionResult> Search(SearchParameters searchParams)
        {
            var model = GetOrCreateSessionModel();

            try
            {
                if (string.IsNullOrWhiteSpace(searchParams.SearchText))
                {
                    return Json(new { success = false, message = "Inserire il testo da cercare" });
                }

                var audioFiles = searchParams.TargetAudioFiles ??
                    model.ExtractionResults.Where(r => r.Success).Select(r => r.OutputAudioPath).ToList();

                model.SearchResults = await _transcriptionService.SearchInTranscriptionsAsync(
                    searchParams.SearchText,
                    audioFiles,
                    searchParams.MinConfidence);

                SaveSessionModel(model);

                return Json(new
                {
                    success = true,
                    matchCount = model.SearchResults.Sum(r => r.Matches.Count),
                    results = model.SearchResults.Select(r => new {
                        audioFile = Path.GetFileName(r.AudioFilePath),
                        matches = r.Matches.Select(m => new {
                            timeIn = m.TimeCodeIn.ToString(@"hh\:mm\:ss\.fff"),
                            timeOut = m.TimeCodeOut.ToString(@"hh\:mm\:ss\.fff"),
                            text = m.Text,
                            similarity = string.Format("{0:F1}%", m.Similarity * 100)
                        })
                    })
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }

        // GET: AudioProcessing/DownloadTranscriptions
        public async Task<ActionResult> DownloadTranscriptions()
        {
            var model = GetOrCreateSessionModel();

            if (!model.TranscriptionResults.Any())
            {
                return HttpNotFound();
            }

            var zipPath = await CreateTranscriptionsZipAsync(model.TranscriptionResults);

            var memory = new MemoryStream();
            using (var stream = new FileStream(zipPath, FileMode.Open))
            {
                await stream.CopyToAsync(memory);
            }
            memory.Position = 0;

            System.IO.File.Delete(zipPath);

            return File(memory, "application/zip", "Trascrizioni.zip");
        }

        // Metodi Helper
        private AudioExtractionViewModel GetOrCreateSessionModel()
        {
            var model = Session["AudioProcessingModel"] as AudioExtractionViewModel;
            if (model == null)
            {
                model = new AudioExtractionViewModel
                {
                    SessionId = Guid.NewGuid().ToString(),
                    CurrentStep = 1
                };
                SaveSessionModel(model);
            }

            return model;
        }

        private void SaveSessionModel(AudioExtractionViewModel model)
        {
            Session["AudioProcessingModel"] = model;
        }

        private string FormatFileSize(long bytes)
        {
            string[] sizes = { "B", "KB", "MB", "GB", "TB" };
            double len = bytes;
            int order = 0;
            while (len >= 1024 && order < sizes.Length - 1)
            {
                order++;
                len = len / 1024;
            }
            return string.Format("{0:0.##} {1}", len, sizes[order]);
        }

        private async Task SaveTranscriptionsAsync(List<TranscriptionResult> transcriptions)
        {
            foreach (var transcription in transcriptions.Where(t => t.Success))
            {
                var outputPath = Path.ChangeExtension(transcription.AudioFilePath, ".srt");
                using (var writer = new StreamWriter(outputPath))
                {
                    int index = 1;
                    foreach (var segment in transcription.Segments)
                    {
                        await writer.WriteLineAsync(index.ToString());
                        await writer.WriteLineAsync(string.Format("{0} --> {1}",
                            FormatTimeCode(segment.TimeCodeIn),
                            FormatTimeCode(segment.TimeCodeOut)));
                        await writer.WriteLineAsync(segment.Text);
                        await writer.WriteLineAsync();
                        index++;
                    }
                }
            }
        }

        private string FormatTimeCode(TimeSpan time)
        {
            return string.Format("{0:00}:{1:00}:{2:00},{3:000}",
                (int)time.TotalHours,
                time.Minutes,
                time.Seconds,
                time.Milliseconds);
        }

        private async Task<string> CreateTranscriptionsZipAsync(List<TranscriptionResult> transcriptions)
        {
            var tempPath = Path.GetTempFileName();

            using (var archive = ZipFile.Open(tempPath, ZipArchiveMode.Create))
            {
                foreach (var transcription in transcriptions.Where(t => t.Success))
                {
                    var fileName = Path.GetFileNameWithoutExtension(transcription.AudioFilePath) + ".srt";
                    var entry = archive.CreateEntry(fileName);

                    using (var entryStream = entry.Open())
                    using (var writer = new StreamWriter(entryStream))
                    {
                        int index = 1;
                        foreach (var segment in transcription.Segments)
                        {
                            await writer.WriteLineAsync(index.ToString());
                            await writer.WriteLineAsync(string.Format("{0} --> {1}",
                                FormatTimeCode(segment.TimeCodeIn),
                                FormatTimeCode(segment.TimeCodeOut)));
                            await writer.WriteLineAsync(segment.Text);
                            await writer.WriteLineAsync();
                            index++;
                        }
                    }
                }
            }

            return tempPath;
        }
    }
}