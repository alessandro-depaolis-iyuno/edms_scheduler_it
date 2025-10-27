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
using System.Web.Mvc;
using System.Diagnostics;
using System.Net;
using EDMS_Scheduler.Web.Infrastructure;
using EDMS_Scheduler.Web.Models;
using System.Threading;
using Xabe.FFmpeg;

namespace EDMS_Scheduler.Web.Controllers
{
    public class VideoController : Controller
    {
        private IAudioSearchService _audioSearchService;
        private static bool _modelInitialized = false;
        private static readonly object _lockObject = new object();
        private static readonly string _tempPath = Path.Combine(Path.GetTempPath(), "VideoSearch");

        public VideoController()
        {

            // Crea la directory temporanea se non esiste
            if (!Directory.Exists(_tempPath))
            {
                Directory.CreateDirectory(_tempPath);
            }
            FFmpegConfig.EnsureInitialized(Server);
        }

        private void InitializeServiceIfNeeded()
        {
            if (_audioSearchService == null)
            {
                try
                {
                    Logger.Instance.Info("=== INITIALIZING AUDIO SERVICE ===");

                    string modelsDirectory = Server.MapPath("~/Models");
                    Logger.Instance.Info($"Models directory path: {modelsDirectory}");

                    if (!Directory.Exists(modelsDirectory))
                    {
                        Logger.Instance.Info("Models directory does not exist, creating it");
                        Directory.CreateDirectory(modelsDirectory);
                    }

                    string whisperModelPath = Path.Combine(modelsDirectory, "ggml-medium.bin");
                    Logger.Instance.Info($"Whisper model path: {whisperModelPath}");

                    if (System.IO.File.Exists(whisperModelPath))
                    {
                        Logger.Instance.Info("Model file exists");
                        var fileInfo = new FileInfo(whisperModelPath);
                        Logger.Instance.Info($"Model file size: {fileInfo.Length / 1024 / 1024} MB");

                        try
                        {
                            using (var fs = System.IO.File.OpenRead(whisperModelPath))
                            {
                                Logger.Instance.Info("Model file is readable");
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Instance.Error($"Cannot read model file: {ex.Message}");
                        }
                    }
                    else
                    {
                        Logger.Instance.Error("Model file does not exist!");
                    }

                    Logger.Instance.Info("Creating WhisperAudioSearchService instance");
                    _audioSearchService = new WhisperAudioSearchService(whisperModelPath);
                    Logger.Instance.Info("WhisperAudioSearchService created successfully");
                }
                catch (Exception ex)
                {
                    Logger.Instance.Error($"Error initializing service: {ex.Message}");
                    Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                    if (ex.InnerException != null)
                    {
                        Logger.Instance.Error($"Inner exception: {ex.InnerException.Message}");
                    }

                    try
                    {
                        string fallbackPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", "ggml-medium.bin");
                        Logger.Instance.Info($"Fallback path: {fallbackPath}");

                        if (System.IO.File.Exists(fallbackPath))
                        {
                            Logger.Instance.Info("Fallback model file exists");
                            _audioSearchService = new WhisperAudioSearchService(fallbackPath);
                            Logger.Instance.Info("Service initialized with fallback path");
                        }
                        else
                        {
                            Logger.Instance.Error("Fallback model file does not exist either!");
                            throw new FileNotFoundException($"Model file not found at primary or fallback path");
                        }
                    }
                    catch (Exception fallbackEx)
                    {
                        Logger.Instance.Error($"Fallback initialization failed: {fallbackEx.Message}");
                        throw;
                    }
                }
            }
            else
            {
                Logger.Instance.Info("Audio service already initialized");
            }
        }

        [HttpGet]
        public ActionResult Index()
        {
            InitializeServiceIfNeeded();
            CheckModelStatus();
            return View(new VideoSearchModel());
        }

        [HttpGet]
        public JsonResult CheckModelExists()
        {
            string modelPath = Server.MapPath("~/Models/ggml-medium.bin");
            bool exists = System.IO.File.Exists(modelPath);
            return Json(new { exists = exists }, JsonRequestBehavior.AllowGet);
        }

        [HttpGet]
        public ActionResult CheckModelStatus()
        {
            if (!_modelInitialized)
            {
                lock (_lockObject)
                {
                    if (!_modelInitialized)
                    {
                        string modelPath = Server.MapPath("~/Models/ggml-medium.bin");
                        bool modelExists = System.IO.File.Exists(modelPath);
                        ViewBag.ModelExists = modelExists;
                        ViewBag.ModelPath = modelPath;
                        _modelInitialized = true;

                        if (!modelExists)
                        {
                            return View("ModelDownload");
                        }
                    }
                }
            }

            return null;
        }

        [HttpGet]
        public JsonResult GetDrives()
        {
            try
            {
                var drives = System.IO.DriveInfo.GetDrives()
                    .Where(d => d.IsReady)
                    .Select(d => new Infrastructure.DriveInfo
                    {
                        Name = d.Name,
                        Path = d.RootDirectory.FullName,
                        Type = d.DriveType.ToString(),
                        TotalSize = d.TotalSize,
                        FreeSpace = d.AvailableFreeSpace
                    })
                    .ToList();

                return Json(drives, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpGet]
        public JsonResult GetFolderContent(string path, bool useCredentials = false, string username = null,
            string password = null, string domain = null, string videoExtensions = null)
        {
            var directoryInfo = new System.IO.DirectoryInfo(path);
            try
            {
                if (useCredentials && !string.IsNullOrEmpty(username) && (path.StartsWith("\\\\") || path.StartsWith("//")))
                {
                    var networkCredential = new NetworkCredential(username, password, domain);

                    using (new NetworkConnection(path, networkCredential))
                    {
                        return GetFolderContentInternal(path, videoExtensions);
                    }
                }
                else
                {
                    return GetFolderContentInternal(path, videoExtensions);
                }
            }
            catch (UnauthorizedAccessException)
            {
                Response.StatusCode = 401;
                return Json(new { error = "Accesso negato. Credenziali richieste." }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Response.StatusCode = 500;
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        private JsonResult GetFolderContentInternal(string path, string videoExtensionsStr)
        {
            if (string.IsNullOrEmpty(path))
            {
                return Json(new Infrastructure.FolderContent
                {
                    Path = "",
                    Directories = new List<Infrastructure.DirectoryInfoItem>(),
                    Files = new List<Infrastructure.FileInfoItem>()
                }, JsonRequestBehavior.AllowGet);
            }

            if (!Directory.Exists(path))
            {
                throw new DirectoryNotFoundException($"La cartella {path} non esiste");
            }

            var folderContent = new Infrastructure.FolderContent
            {
                Path = path
            };

            var directoryInfo = new System.IO.DirectoryInfo(path);

            // Ottieni le sottocartelle
            foreach (var dir in directoryInfo.GetDirectories())
            {
                try
                {
                    folderContent.Directories.Add(new Infrastructure.DirectoryInfoItem
                    {
                        Name = dir.Name,
                        Path = dir.FullName,
                        LastModified = dir.LastWriteTime
                    });
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
            }

            // Definisci estensioni video predefinite se non specificate
            // Aggiunti i formati QuickTime (.mov e .qt)
            var videoExtensions = new[] { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".qt", ".m4v" };

            if (!string.IsNullOrEmpty(videoExtensionsStr))
            {
                videoExtensions = videoExtensionsStr.Split(',')
                    .Select(e => e.Trim().ToLowerInvariant())
                    .Where(e => !string.IsNullOrEmpty(e))
                    .ToArray();
            }

            // Ottieni i file video
            foreach (var file in directoryInfo.GetFiles())
            {
                try
                {
                    if (videoExtensions.Contains(file.Extension.ToLowerInvariant()))
                    {
                        folderContent.Files.Add(new Infrastructure.FileInfoItem
                        {
                            Name = file.Name,
                            Path = file.FullName,
                            Size = file.Length,
                            LastModified = file.LastWriteTime,
                            Extension = file.Extension
                        });
                    }
                }
                catch (UnauthorizedAccessException)
                {
                    continue;
                }
            }

            return Json(folderContent, JsonRequestBehavior.AllowGet); 
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<ActionResult> SearchVideo(VideoSearchModel model)
        {
            Logger.Instance.Info("=== START VIDEO SEARCH ===");
            Logger.Instance.Info($"FolderPath: {model.FolderPath}");
            Logger.Instance.Info($"Phrase: {model.Phrase}");
            Logger.Instance.Info($"Language: {model.Language}");

            InitializeServiceIfNeeded();

            if (_audioSearchService == null)
            {
                Logger.Instance.Error("AudioSearchService is NULL after initialization!");
                ModelState.AddModelError("", "Servizio di ricerca non inizializzato correttamente");
                return View("Index", model);
            }

            List<VideoSearchResultModel> results = new List<VideoSearchResultModel>();

            if (!ModelState.IsValid)
            {
                Logger.Instance.Info("ModelState is not valid");
                return View("Index", model);
            }

            try
            {
                Logger.Instance.Info($"Checking if folder exists: {model.FolderPath}");

                if (!Directory.Exists(model.FolderPath))
                {
                    Logger.Instance.Info("Folder does not exist, checking credentials");

                    if (model.UseNetworkCredentials)
                    {
                        try
                        {
                            var networkCredential = new NetworkCredential(
                                model.NetworkUsername,
                                model.NetworkPassword,
                                string.IsNullOrEmpty(model.NetworkDomain) ? null : model.NetworkDomain
                            );

                            Logger.Instance.Info($"Using network credentials for user: {model.NetworkUsername}");

                            using (new NetworkConnection(model.FolderPath, networkCredential))
                            {
                                if (!Directory.Exists(model.FolderPath))
                                {
                                    Logger.Instance.Error("Folder still not accessible with credentials");
                                    ModelState.AddModelError("FolderPath", "La cartella specificata non esiste o le credenziali non sono corrette");
                                    return View("Index", model);
                                }

                                Logger.Instance.Info("Starting search with network credentials");
                                results = await SearchPhraseInVideoFiles(model);
                                Logger.Instance.Info($"Search completed. Found {results.Count} results");
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Instance.Error($"Error accessing folder with credentials: {ex.Message}");
                            Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                            ModelState.AddModelError("FolderPath", $"Errore nell'accesso alla cartella: {ex.Message}");
                            return View("Index", model);
                        }
                    }
                    else
                    {
                        Logger.Instance.Error("Folder does not exist and no credentials provided");
                        ModelState.AddModelError("FolderPath", "La cartella specificata non esiste");
                        return View("Index", model);
                    }
                }
                else
                {
                    Logger.Instance.Info("Folder exists, starting search");
                    results = await SearchPhraseInVideoFiles(model);
                    Logger.Instance.Info($"Search completed. Found {results.Count} results");
                }

                TempData["SearchText"] = model.Phrase;
                TempData["SearchResults"] = results;

                Logger.Instance.Info("=== VIDEO SEARCH COMPLETED SUCCESSFULLY ===");
                return View("VideoResults", results);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Unexpected error during search: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                if (ex.InnerException != null)
                {
                    Logger.Instance.Error($"Inner exception: {ex.InnerException.Message}");
                    Logger.Instance.Error($"Inner stack trace: {ex.InnerException.StackTrace}");
                }

                ModelState.AddModelError("", $"Errore durante la ricerca: {ex.Message}");
                return View("Index", model);
            }
        }

        private async Task<List<VideoSearchResultModel>> SearchPhraseInVideoFiles(VideoSearchModel model)
        {
            Logger.Instance.Info("=== SEARCHING IN VIDEO FILES ===");
            var results = new List<VideoSearchResultModel>();

            try
            {
                // Ottieni le estensioni video
                string[] videoExtensions = (model.VideoExtensions ?? ".mp4, .avi, .mov, .mkv, .wmv, .qt, .m4v")
                    .Split(',')
                    .Select(e => e.Trim().ToLowerInvariant())
                    .Where(e => !string.IsNullOrEmpty(e))
                    .ToArray();

                Logger.Instance.Info($"Video extensions: {string.Join(", ", videoExtensions)}");

                // Trova tutti i file video nella cartella
                var videoFiles = FindVideoFiles(model.FolderPath, videoExtensions);
                Logger.Instance.Info($"Found {videoFiles.Count} video files");

                // Per ogni file video
                foreach (var videoFile in videoFiles)
                {
                    Logger.Instance.Info($"Processing video file: {Path.GetFileName(videoFile)}");

                    var searchResult = new VideoSearchResultModel
                    {
                        FileName = Path.GetFileName(videoFile),
                        FilePath = videoFile
                    };

                    try
                    {
                        // 1. Estrai l'audio dal video
                        string audioFile = await ExtractAudioFromVideo(videoFile, model.AudioQuality);
                        Logger.Instance.Info($"Audio extracted to: {audioFile}");

                        // 2. Cerca la frase nell'audio estratto
                        var occurrences = await _audioSearchService.SearchPhraseInProToolsFiles(
                            Path.GetDirectoryName(audioFile),
                            model.Phrase,
                            model.Language);

                        // 3. Converti i risultati in VideoOccurrence
                        foreach (var fileResult in occurrences)
                        {
                            foreach (var occurrence in fileResult.Occurrences)
                            {
                                searchResult.Occurrences.Add(new VideoOccurrence
                                {
                                    StartTime = occurrence.StartTime,
                                    EndTime = occurrence.EndTime,
                                    Text = occurrence.Text,
                                    Confidence = occurrence.Confidence
                                });
                            }
                        }

                        Logger.Instance.Info($"Found {searchResult.Occurrences.Count} occurrences in {searchResult.FileName}");

                        // Aggiungi ai risultati solo se ci sono occorrenze
                        if (searchResult.Occurrences.Any())
                        {
                            results.Add(searchResult);
                        }

                        // 4. Elimina il file audio temporaneo
                        try
                        {
                            if (System.IO.File.Exists(audioFile))
                            {
                                System.IO.File.Delete(audioFile);
                                Logger.Instance.Info($"Temporary audio file deleted: {audioFile}");
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Instance.Warning($"Could not delete temporary audio file: {ex.Message}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Instance.Error($"Error processing video file {videoFile}: {ex.Message}");
                        Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in SearchPhraseInVideoFiles: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                throw;
            }

            return results;
        }

        private List<string> FindVideoFiles(string folderPath, string[] videoExtensions)
        {
            return Directory.GetFiles(folderPath, "*.*", SearchOption.AllDirectories)
                .Where(f => videoExtensions.Contains(Path.GetExtension(f).ToLowerInvariant()))
                .ToList();
        }
        private async Task<string> ExtractAudioFromVideo(string videoPath, string audioQuality)
        {
            Logger.Instance.Info($"Extracting audio from video: {videoPath}");

            // Crea un nome file temporaneo per l'audio estratto
            string outputAudioFile = Path.Combine(_tempPath, $"{Guid.NewGuid()}.wav");

            try
            {
                // Assicurati che esista la directory temporanea
                if (!Directory.Exists(_tempPath))
                {
                    Directory.CreateDirectory(_tempPath);
                }

                // Configura le opzioni di qualità in base al parametro
                string qualityParams;
                switch (audioQuality?.ToLowerInvariant())
                {
                    case "high":
                        qualityParams = "-ar 48000 -ac 2"; // 48kHz, Stereo
                        break;
                    case "low":
                        qualityParams = "-ar 16000 -ac 1"; // 16kHz, Mono
                        break;
                    case "medium":
                    default:
                        qualityParams = "-ar 22050 -ac 1"; // 22.05kHz, Mono
                        break;
                }

                Logger.Instance.Info($"Audio quality: {audioQuality}, Quality params: {qualityParams}");

                // Utilizza la API di base di Xabe.FFmpeg (compatibile con tutte le versioni)
                var conversion = FFmpeg.Conversions.New();

                // Crea la stringa di comando FFmpeg completa
                string arguments = $"-i \"{videoPath}\" -vn -acodec pcm_s16le {qualityParams} \"{outputAudioFile}\" -y";
                Logger.Instance.Info($"FFmpeg command: {arguments}");

                // Avvia la conversione
                var result = await conversion.Start(arguments);

                // Verifica che il file sia stato creato
                if (System.IO.File.Exists(outputAudioFile))
                {
                    var fileInfo = new FileInfo(outputAudioFile);
                    Logger.Instance.Info($"Audio extraction completed successfully: {outputAudioFile}");
                    Logger.Instance.Info($"File size: {fileInfo.Length / 1024} KB");
                    return outputAudioFile;
                }
                else
                {
                    throw new FileNotFoundException($"FFmpeg did not create the output file", outputAudioFile);
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error extracting audio: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                // Se il metodo sopra fallisce, usa un processo diretto come fallback
                try
                {
                    Logger.Instance.Info("Trying direct process approach as fallback...");

                    // Cerca ffmpeg
                    string ffmpegExe = FindFFmpegExecutable();

                    // Configura le opzioni di qualità in base al parametro
                    string qualityParams;
                    switch (audioQuality?.ToLowerInvariant())
                    {
                        case "high":
                            qualityParams = "-ar 48000 -ac 2"; // 48kHz, Stereo
                            break;
                        case "low":
                            qualityParams = "-ar 16000 -ac 1"; // 16kHz, Mono
                            break;
                        case "medium":
                        default:
                            qualityParams = "-ar 22050 -ac 1"; // 22.05kHz, Mono
                            break;
                    }

                    // Usa Process direttamente
                    using (var process = new System.Diagnostics.Process())
                    {
                        process.StartInfo.FileName = ffmpegExe;
                        process.StartInfo.Arguments = $"-i \"{videoPath}\" -vn -acodec pcm_s16le {qualityParams} \"{outputAudioFile}\" -y";
                        process.StartInfo.UseShellExecute = false;
                        process.StartInfo.CreateNoWindow = true;
                        process.StartInfo.RedirectStandardOutput = true;
                        process.StartInfo.RedirectStandardError = true;

                        var outputBuilder = new System.Text.StringBuilder();
                        var errorBuilder = new System.Text.StringBuilder();

                        process.OutputDataReceived += (sender, args) => {
                            if (!string.IsNullOrEmpty(args.Data))
                                outputBuilder.AppendLine(args.Data);
                        };

                        process.ErrorDataReceived += (sender, args) => {
                            if (!string.IsNullOrEmpty(args.Data))
                                errorBuilder.AppendLine(args.Data);
                        };

                        process.Start();
                        process.BeginOutputReadLine();
                        process.BeginErrorReadLine();

                        await Task.Run(() => process.WaitForExit());

                        if (process.ExitCode != 0)
                        {
                            string errorOutput = errorBuilder.ToString();
                            Logger.Instance.Error($"FFmpeg error: {errorOutput}");
                            throw new Exception($"FFmpeg process exited with code {process.ExitCode}: {errorOutput}");
                        }

                        Logger.Instance.Info("Audio extraction completed with fallback method");
                    }

                    if (System.IO.File.Exists(outputAudioFile))
                    {
                        return outputAudioFile;
                    }
                    else
                    {
                        throw new FileNotFoundException("Output file not created with fallback method", outputAudioFile);
                    }
                }
                catch (Exception fallbackEx)
                {
                    Logger.Instance.Error($"Fallback method failed: {fallbackEx.Message}");
                    throw new Exception($"Errore nell'estrazione dell'audio dal video: {ex.Message}\nFallback error: {fallbackEx.Message}", ex);
                }
            }
        }

        // Metodo per trovare l'eseguibile di FFmpeg
        private string FindFFmpegExecutable()
        {
            // Controlla prima nella cartella bin/ffmpeg
            string ffmpegPath = Server.MapPath("~/bin/ffmpeg/ffmpeg.exe");
            if (System.IO.File.Exists(ffmpegPath))
            {
                return ffmpegPath;
            }

            // Prova nella cartella bin
            ffmpegPath = Server.MapPath("~/bin/ffmpeg.exe");
            if (System.IO.File.Exists(ffmpegPath))
            {
                return ffmpegPath;
            }

            // Altrimenti usa il comando globale
            return "ffmpeg";
        }


        [HttpGet]
        public ActionResult PlayVideo(string filePath, int startTimeMs, int endTimeMs)
        {
            if (!System.IO.File.Exists(filePath))
            {
                return HttpNotFound();
            }

            // Crea un file .m3u per lo streaming con il punto di inizio
            string m3uContent = $"#EXTM3U\n#EXTVLCOPT:start-time={startTimeMs / 1000.0}\n{filePath}";

            return Content(m3uContent, "audio/x-mpegurl");
        }

        [HttpGet]
        public ActionResult VideoResults()
        {
            // Recupera i risultati salvati in TempData
            if (TempData["SearchResults"] != null)
            {
                var results = TempData["SearchResults"] as List<VideoSearchResultModel>;
                return View(results);
            }

            // Se non ci sono risultati, reindirizza alla pagina di ricerca
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult GenerateScript(string filePath)
        {
            if (!System.IO.File.Exists(filePath))
            {
                return HttpNotFound();
            }

            if (TempData["SearchResults"] != null)
            {
                var allResults = TempData["SearchResults"] as List<VideoSearchResultModel>;
                var result = allResults.FirstOrDefault(r => r.FilePath == filePath);

                if (result != null)
                {
                    return View("ScriptGenerator", result);
                }
            }

            return RedirectToAction("Index");
        }
    }
}