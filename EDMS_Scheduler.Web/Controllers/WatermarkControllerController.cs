using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Web.Infrastructure;
using EDMS_Scheduler.Web.Models;
using Xabe.FFmpeg;

namespace EDMS_Scheduler.Web.Controllers
{
    public class WatermarkController : Controller
    {
        private IVideoWatermarkService _videoWatermarkService;
        private static bool _serviceInitialized = false;
        private static readonly object _lockObject = new object();

        public WatermarkController()
        {
        }

        private void InitializeServiceIfNeeded()
        {
            Logger.Instance.Info("=== InitializeServiceIfNeeded ===");
            if (_videoWatermarkService == null)
            {
                try
                {
                    Logger.Instance.Info("=== INITIALIZING VIDEO WATERMARK SERVICE ===");

                    _videoWatermarkService = new VideoWatermarkService();

                    Logger.Instance.Info("VideoWatermarkService created successfully");
                }
                catch (Exception ex)
                {
                    Logger.Instance.Error($"Error initializing video service: {ex.Message}");
                    Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                    if (ex.InnerException != null)
                    {
                        Logger.Instance.Error($"Inner exception: {ex.InnerException.Message}");
                    }

                    throw;
                }
            }
            else
            {
                Logger.Instance.Info("Video watermark service already initialized");
            }
        }

        [HttpGet]
        public ActionResult Index()
        {
            InitializeServiceIfNeeded();
            return View(new VideoWatermarkModel());
        }
        [HttpPost]
        
        public async Task<ActionResult> ApplyWatermark(VideoWatermarkModel model)
        {
            Logger.Instance.Info("=== START WATERMARK APPLICATION ===");
            Logger.Instance.Info($"Directory Path: {model.VideoPath}");
            Logger.Instance.Info($"OutputPath: {model.OutputPath}");

            InitializeServiceIfNeeded();

            if (_videoWatermarkService == null)
            {
                Logger.Instance.Error("VideoWatermarkService is NULL after initialization!");
                ModelState.AddModelError("", "Servizio di watermarking non inizializzato correttamente");
                return View("Index", model);
            }

            if (!ModelState.IsValid)
            {
                Logger.Instance.Info("ModelState is not valid");
                return View("Index", model);
            }

            try
            {
                Logger.Instance.Info($"Checking if directory exists: {model.VideoPath}");
                List<VideoWatermarkResult> allResults = new List<VideoWatermarkResult>();

                // Verifica se la directory esiste
                if (!Directory.Exists(model.VideoPath))
                {
                    Logger.Instance.Info("Directory does not exist, checking credentials");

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

                            using (new NetworkConnection(model.VideoPath, networkCredential))
                            {
                                if (!Directory.Exists(model.VideoPath))
                                {
                                    Logger.Instance.Error("Directory still not accessible with credentials");
                                    ModelState.AddModelError("VideoPath", "La directory specificata non esiste o le credenziali non sono corrette");
                                    return View("Index", model);
                                }

                                // Processa i file video con credenziali di rete
                                allResults = await ProcessVideoDirectory(model);
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Instance.Error($"Error accessing directory with credentials: {ex.Message}");
                            ModelState.AddModelError("VideoPath", $"Errore nell'accesso alla directory: {ex.Message}");
                            return View("Index", model);
                        }
                    }
                    else
                    {
                        Logger.Instance.Error("Directory does not exist and no credentials provided");
                        ModelState.AddModelError("VideoPath", "La directory specificata non esiste");
                        return View("Index", model);
                    }
                }
                else
                {
                    Logger.Instance.Info("Directory exists, processing video files");
                    // Processa i file video normalmente
                    allResults = await ProcessVideoDirectory(model);
                }

                // Controlla se sono stati elaborati file
                if (!allResults.Any())
                {
                    Logger.Instance.Error("No video files found in directory");
                    ModelState.AddModelError("VideoPath", "Nessun file video trovato nella directory specificata");
                    return View("Index", model);
                }
                var myresult = RemoveFiles(model);
                // Salva i risultati in TempData
                TempData["WatermarkResults"] = allResults;

                Logger.Instance.Info($"=== WATERMARK APPLICATION COMPLETED - Processed {allResults.Count} files ===");
                  return View("Results", allResults);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Unexpected error during watermark application: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                ModelState.AddModelError("", $"Errore durante l'applicazione del watermark: {ex.Message}");
                return View("Index", model);
            }
        }

        private async Task<List<VideoWatermarkResult>> RemoveFiles(VideoWatermarkModel model)
        {
            var results = new List<VideoWatermarkResult>();

            try
            {
                // Trova tutti i file video nella directory
                var videoFiles = GetVideoFilesInDirectory(model.VideoPath);
                Logger.Instance.Info($"Found {videoFiles.Count} video files in directory");

                if (!videoFiles.Any())
                {
                    Logger.Instance.Warn("No video files found in directory");
                    return results;
                }

                // Processa ogni file video
                foreach (var videoFile in videoFiles)
                {
                    try
                    {
                        Logger.Instance.Info($"Delete video file: {Path.GetFileName(videoFile)}");

                        // Crea un modello specifico per questo file
                        System.IO.File.Delete(videoFile);
                    }
                    catch (Exception ex)
                    {
                        Logger.Instance.Error($"Error deleting file {Path.GetFileName(videoFile)}: {ex.Message}");

                       
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in ProcessVideoDirectory: {ex.Message}");
                throw;
            }

            return results;
        }

        private async Task<List<VideoWatermarkResult>> ProcessVideoDirectory(VideoWatermarkModel model)
        {
            var results = new List<VideoWatermarkResult>();

            try
            {
                // Trova tutti i file video nella directory
                var videoFiles = GetVideoFilesInDirectory(model.VideoPath);
                Logger.Instance.Info($"Found {videoFiles.Count} video files in directory");

                if (!videoFiles.Any())
                {
                    Logger.Instance.Warn("No video files found in directory");
                    return results;
                }

                // Processa ogni file video
                foreach (var videoFile in videoFiles)
                {
                    try
                    {
                        Logger.Instance.Info($"Processing video file: {Path.GetFileName(videoFile)}");

                        // Crea un modello specifico per questo file
                        var fileModel = new VideoWatermarkModel
                        {
                            VideoPath = videoFile,
                            OutputPath = model.OutputPath,
                            WatermarkType = model.WatermarkType,
                            UseNetworkCredentials = model.UseNetworkCredentials,
                            NetworkUsername = model.NetworkUsername,
                            NetworkPassword = model.NetworkPassword,
                            NetworkDomain = model.NetworkDomain
                        };

                        // Valida il file video
                        if (!await _videoWatermarkService.ValidateVideoFileAsync(videoFile))
                        {
                            Logger.Instance.Warn($"Invalid video file skipped: {Path.GetFileName(videoFile)}");

                            results.Add(new VideoWatermarkResult
                            {
                                Success = false,
                                ErrorMessage = "File video non valido o non supportato",
                                InputFileName = Path.GetFileName(videoFile),
                                InputFilePath = videoFile
                            });
                            continue;
                        }

                        // Ottieni informazioni sul video
                        try
                        {
                            string resolution = await _videoWatermarkService.GetVideoResolutionAsync(videoFile);
                            Logger.Instance.Info($"Video {Path.GetFileName(videoFile)} resolution: {resolution}");
                        }
                        catch (Exception ex)
                        {
                            Logger.Instance.Warn($"Could not get resolution for {Path.GetFileName(videoFile)}: {ex.Message}");
                        }

                        // Applica il watermark
                        var result = await _videoWatermarkService.ApplyWatermarkAsync(fileModel);
                        Logger.Instance.Info($"Watermark application for {Path.GetFileName(videoFile)} - Success: {result.Success}");

                        results.Add(result);
                    }
                    catch (Exception ex)
                    {
                        Logger.Instance.Error($"Error processing file {Path.GetFileName(videoFile)}: {ex.Message}");

                        results.Add(new VideoWatermarkResult
                        {
                            Success = false,
                            ErrorMessage = ex.Message,
                            InputFileName = Path.GetFileName(videoFile),
                            InputFilePath = videoFile
                        });
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in ProcessVideoDirectory: {ex.Message}");
                throw;
            }

            return results;
        }

        private List<string> GetVideoFilesInDirectory(string directoryPath)
        {
            try
            {
                // Estensioni video supportate
                var videoExtensions = new[] { ".mov", ".mp4", ".avi", ".mkv", ".wmv", ".m4v", ".flv", ".webm" };

                // Cerca tutti i file video nella directory (non ricorsivo)
                var videoFiles = Directory.GetFiles(directoryPath, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(file => videoExtensions.Contains(Path.GetExtension(file).ToLowerInvariant()))
                    .OrderBy(file => Path.GetFileName(file))
                    .ToList();

                Logger.Instance.Info($"Video files found:");
                foreach (var file in videoFiles)
                {
                    Logger.Instance.Info($"  - {Path.GetFileName(file)} ({GetFileSizeMB(file)} MB)");
                }

                return videoFiles;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error getting video files from directory: {ex.Message}");
                return new List<string>();
            }
        }

        private string GetFileSizeMB(string filePath)
        {
            try
            {
                var fileInfo = new FileInfo(filePath);
                return (fileInfo.Length / 1024.0 / 1024.0).ToString("F1");
            }
            catch
            {
                return "Unknown";
            }
        }
        //[HttpPost]
        //
        //public async Task<ActionResult> ApplyWatermark(VideoWatermarkModel model)
        //{
        //    Logger.Instance.Info("=== START WATERMARK APPLICATION ===");
        //    Logger.Instance.Info($"VideoPath: {model.VideoPath}");
        //    Logger.Instance.Info($"OutputPath: {model.OutputPath}");
        //   //Logger.Instance.Info($"WatermarkType: {model.WatermarkType}");

        //    InitializeServiceIfNeeded();

        //    // Verifica che il servizio sia inizializzato
        //    if (_videoWatermarkService == null)
        //    {
        //        Logger.Instance.Error("VideoWatermarkService is NULL after initialization!");
        //        ModelState.AddModelError("", "Servizio di watermarking non inizializzato correttamente");
        //        return View("Index", model);
        //    }

        //    if (!ModelState.IsValid)
        //    {
        //        Logger.Instance.Info("ModelState is not valid");
        //        return View("Index", model);
        //    }

        //    try
        //    {
        //        Logger.Instance.Info($"Checking if video exists: {model.VideoPath}");
        //        Logger.Instance.Info($"UseNetworkCredentials {model.UseNetworkCredentials} - {model.NetworkUsername}");

        //        // Gestione accesso file di rete (simile ad AudioController)
        //        VideoWatermarkResult result = null;

        //        if (!_videoWatermarkService.CheckVideoExists(model.VideoPath))
        //        {
        //            Logger.Instance.Info("Video does not exist, checking credentials");
        //            var test = Directory.Exists(model.VideoPath);
        //            var fexist = System.IO.File.Exists(model.VideoPath); //_videoWatermarkService.CheckVideoExists(model.VideoPath);
        //            if (model.UseNetworkCredentials)
        //            {
        //                try
        //                {
        //                    var networkCredential = new NetworkCredential(
        //                        model.NetworkUsername,
        //                        model.NetworkPassword,
        //                        string.IsNullOrEmpty(model.NetworkDomain) ? null : model.NetworkDomain
        //                    );

        //                    Logger.Instance.Info($"Using network credentials for user: {model.NetworkUsername}");

        //                    using (new NetworkConnection(Path.GetDirectoryName(model.VideoPath), networkCredential))
        //                    {
        //                        if (!_videoWatermarkService.CheckVideoExists(model.VideoPath))
        //                        {
        //                            Logger.Instance.Error("Video still not accessible with credentials");
        //                            ModelState.AddModelError("VideoPath", "Il file video specificato non esiste o le credenziali non sono corrette");
        //                            return View("Index", model);
        //                        }

        //                        Logger.Instance.Info("Starting watermark application with network credentials");
        //                        result = await _videoWatermarkService.ApplyWatermarkAsync(model);
        //                        Logger.Instance.Info($"Watermark application completed. Success: {result.Success}");
        //                    }
        //                }
        //                catch (Exception ex)
        //                {
        //                    Logger.Instance.Error($"Error accessing video with credentials: {ex.Message}");
        //                    Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
        //                    ModelState.AddModelError("VideoPath", $"Errore nell'accesso al file video: {ex.Message}");
        //                    return View("Index", model);
        //                }
        //            }
        //            else
        //            {
        //                Logger.Instance.Error("Video does not exist and no credentials provided");
        //                ModelState.AddModelError("VideoPath", "Il file video specificato non esiste");
        //                return View("Index", model);
        //            }
        //        }
        //        else
        //        {
        //            Logger.Instance.Info("Video exists, starting watermark application");

        //            // Valida il file video
        //            if (!await _videoWatermarkService.ValidateVideoFileAsync(model.VideoPath))
        //            {
        //                Logger.Instance.Error("Invalid video file");
        //                ModelState.AddModelError("VideoPath", "Il file specificato non è un video valido o non è supportato");
        //                return View("Index", model);
        //            }

        //            // Ottieni informazioni sul video per il log
        //            try
        //            {
        //                string resolution = await _videoWatermarkService.GetVideoResolutionAsync(model.VideoPath);
        //                Logger.Instance.Info($"Video resolution: {resolution}");
        //            }
        //            catch (Exception ex)
        //            {
        //                Logger.Instance.Warn($"Could not get video resolution: {ex.Message}");
        //            }

        //            Logger.Instance.Info("Starting watermark application");
        //            result = await _videoWatermarkService.ApplyWatermarkAsync(model);
        //            Logger.Instance.Info($"Watermark application completed. Success: {result.Success}");
        //        }

        //        // Salva i risultati in TempData per la pagina dei risultati
        //        TempData["WatermarkResult"] = result;

        //        Logger.Instance.Info("=== WATERMARK APPLICATION COMPLETED SUCCESSFULLY ===");
        //        return View("Results", result);
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.Instance.Error($"Unexpected error during watermark application: {ex.Message}");
        //        Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

        //        if (ex.InnerException != null)
        //        {
        //            Logger.Instance.Error($"Inner exception: {ex.InnerException.Message}");
        //            Logger.Instance.Error($"Inner stack trace: {ex.InnerException.StackTrace}");
        //        }

        //        ModelState.AddModelError("", $"Errore durante l'applicazione del watermark: {ex.Message}");
        //        return View("Index", model);
        //    }
        //}

        [HttpPost]
        public JsonResult CheckVideoAccess(string videoPath)
        {
            try
            {
                InitializeServiceIfNeeded();

                // Prova ad accedere al file video
                if (_videoWatermarkService.CheckVideoExists(videoPath))
                {
                    // Accesso riuscito senza credenziali
                    return Json(new { requiresCredentials = false });
                }

                // Probabilmente richiede credenziali o non esiste
                return Json(new { requiresCredentials = true });
            }
            catch (UnauthorizedAccessException)
            {
                // Accesso negato - richiede credenziali
                return Json(new { requiresCredentials = true });
            }
            catch (Exception)
            {
                // Altro errore - probabilmente il file non esiste
                return Json(new { requiresCredentials = true });
            }
        }

        [HttpPost]
        public async Task<JsonResult> ValidateVideo(string videoPath)
        {
            try
            {
                InitializeServiceIfNeeded();

                if (!_videoWatermarkService.CheckVideoExists(videoPath) )
                    if (!_videoWatermarkService.CheckVideoExists(videoPath) )
                {
                    return Json(new { valid = false, message = "File non trovato" });
                }

                bool isValid = await _videoWatermarkService.ValidateVideoFileAsync(videoPath);
                if (!isValid)
                {
                    return Json(new { valid = false, message = "File non è un video valido o formato non supportato" });
                }

                string resolution = await _videoWatermarkService.GetVideoResolutionAsync(videoPath);
                return Json(new { valid = true, resolution = resolution });
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error validating video: {ex.Message}");
                return Json(new { valid = false, message = ex.Message });
            }
        }
         
        [HttpGet]
        public ActionResult Results(string sessionId)
        {
            // Recupera i risultati salvati in TempData
            if (TempData["WatermarkResult"] != null)
            {
                var result = TempData["WatermarkResult"] as VideoWatermarkResult;
                return View(result);
            }

            // Se non ci sono risultati, reindirizza alla pagina principale
            return RedirectToAction("Index");
        }

        [HttpGet]
        public ActionResult DownloadVideo(string videoPath)
        {
            try
            {
                if (!System.IO.File.Exists(videoPath))
                {
                    return HttpNotFound();
                }

                var fileName = Path.GetFileName(videoPath);
                var mimeType = GetMimeType(Path.GetExtension(videoPath));

                return File(videoPath, mimeType, fileName);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error downloading video: {ex.Message}");
                return new HttpStatusCodeResult(500, "Errore durante il download del video");
            }
        }

        [HttpGet]
        public JsonResult GetSupportedFormats()
        {
            try
            {
                InitializeServiceIfNeeded();
                var formats = _videoWatermarkService.GetSupportedVideoFormats();
                return Json(new { formats = formats }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error getting supported formats: {ex.Message}");
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet]
        public JsonResult CheckFFmpegStatus()
        {
            try
            {
                InitializeServiceIfNeeded();

                bool isReady = _videoWatermarkService.IsFFmpegReady();

                return Json(new
                {
                    ready = isReady,
                    message = isReady ? "FFmpeg is ready" : "FFmpeg not available"
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error checking FFmpeg status: {ex.Message}");
                return Json(new
                {
                    ready = false,
                    message = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        [HttpPost]
        
        public JsonResult ForceFFmpegDownload()
        {
            try
            {
                Logger.Instance.Info("Manual FFmpeg download requested");

                InitializeServiceIfNeeded();

                // Forza re-inizializzazione (che include download se necessario)
                _videoWatermarkService.ReinitializeFFmpeg();

                bool isReady = _videoWatermarkService.IsFFmpegReady();

                return Json(new
                {
                    success = isReady,
                    message = isReady ?
                        "FFmpeg downloaded and configured successfully" :
                        "FFmpeg download failed - check logs for details"
                });
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error during manual FFmpeg download: {ex.Message}");
                return Json(new
                {
                    success = false,
                    message = ex.Message
                });
            }
        }

        [HttpGet]
        public JsonResult GetFFmpegInfo()
        {
            try
            {
                InitializeServiceIfNeeded();

                // Tenta di ottenere informazioni sulla versione di FFmpeg
                var process = new System.Diagnostics.Process
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "ffmpeg",
                        Arguments = "-version",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    }
                };

                process.Start();
                string output = process.StandardOutput.ReadToEnd();
                string error = process.StandardError.ReadToEnd();
                process.WaitForExit(5000);

                if (process.ExitCode == 0)
                {
                    // Estrai la versione dalla prima riga
                    string version = output.Split('\n')[0];

                    return Json(new
                    {
                        available = true,
                        version = version,
                        fullOutput = output
                    }, JsonRequestBehavior.AllowGet);
                }
                else
                {
                    return Json(new
                    {
                        available = false,
                        error = error
                    }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    available = false,
                    error = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }




        //new
        

        [HttpPost]
        
        public async Task<JsonResult> ValidateVideoDirectory(string directoryPath)
        {
            try
            {
                // L'inizializzazione del servizio farà automaticamente il download di FFmpeg se necessario
                InitializeServiceIfNeeded();

                // Verifica che FFmpeg sia pronto
                if (!_videoWatermarkService.IsFFmpegReady())
                {
                    return Json(new
                    {
                        valid = false,
                        message = "FFmpeg non disponibile. Controlla i log del server per dettagli.",
                        fileCount = 0
                    });
                }

                // Verifica se la directory esiste
                if (!Directory.Exists(directoryPath))
                {
                    return Json(new
                    {
                        valid = false,
                        message = "Directory non trovata",
                        fileCount = 0
                    });
                }

                // Trova tutti i file video nella directory
                var videoFiles = _videoWatermarkService.GetVideoFilesInDirectory(directoryPath);

                if (!videoFiles.Any())
                {
                    return Json(new
                    {
                        valid = false,
                        message = "Nessun file video trovato nella directory",
                        fileCount = 0,
                        supportedFormats = string.Join(", ", _videoWatermarkService.GetSupportedVideoFormats())
                    });
                }

                // Valida alcuni file video (primi 5 per performance)
                var validationResults = new List<object>();
                int validFiles = 0;
                int invalidFiles = 0;

                foreach (var videoFile in videoFiles)
                {
                    try
                    {
                        bool isValid = await _videoWatermarkService.ValidateVideoFileAsync(videoFile);

                        if (isValid)
                        {
                            string resolution = await _videoWatermarkService.GetVideoResolutionAsync(videoFile);
                            validFiles++;

                            validationResults.Add(new
                            {
                                fileName = Path.GetFileName(videoFile),
                                resolution = resolution,
                                valid = true
                            });
                        }
                        else
                        {
                            invalidFiles++;
                            validationResults.Add(new
                            {
                                fileName = Path.GetFileName(videoFile),
                                valid = false,
                                message = "Formato non supportato"
                            });
                        }
                    }
                    catch (Exception ex)
                    {
                        invalidFiles++;
                        validationResults.Add(new
                        {
                            fileName = Path.GetFileName(videoFile),
                            valid = false,
                            message = ex.Message
                        });
                    }
                }

                return Json(new
                {
                    valid = validFiles > 0,
                    message = validFiles > 0 ?
                        $"Trovati {videoFiles.Count} file video, {validFiles} validi" :
                        "Nessun file video valido trovato",
                    fileCount = videoFiles.Count,
                    validFiles = validFiles,
                    invalidFiles = invalidFiles,
                    sampleFiles = validationResults,
                    hasMoreFiles = videoFiles.Count > 5
                });
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error validating video directory: {ex.Message}");
                return Json(new
                {
                    valid = false,
                    message = ex.Message,
                    fileCount = 0
                });
            }
        }

        // Metodo opzionale per diagnosticare problemi FFmpeg
        [HttpGet]
        public JsonResult DiagnoseFFmpeg()
        {
            try
            {
                var diagnostics = new
                {
                    AppDataPath = HttpContext.Server.MapPath("~/bin/FFmpeg"),
                    SystemPath = Environment.GetEnvironmentVariable("PATH"),
                    CurrentDirectory = Directory.GetCurrentDirectory(),
                    ApplicationBase = AppDomain.CurrentDomain.BaseDirectory,
                    FFmpegExists = new
                    {
                        InAppData = System.IO.File.Exists(Path.Combine(HttpContext.Server.MapPath("~/bin/FFmpeg"), "ffmpeg.exe")),
                        InSystemPath = IsFFmpegInPath(),
                        InCommonLocations = CheckCommonFFmpegLocations()
                    }
                };

                return Json(diagnostics, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { error = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        private bool IsFFmpegInPath()
        {
            try
            {
                var process = new System.Diagnostics.Process
                {
                    StartInfo = new System.Diagnostics.ProcessStartInfo
                    {
                        FileName = "ffmpeg",
                        Arguments = "-version",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        CreateNoWindow = true
                    }
                };
                process.Start();
                process.WaitForExit(3000);
                return process.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private object CheckCommonFFmpegLocations()
        {
            var locations = new[] {
        @"C:\ffmpeg\bin\ffmpeg.exe",
        @"C:\Program Files\FFmpeg\bin\ffmpeg.exe",
        @"C:\Program Files (x86)\FFmpeg\bin\ffmpeg.exe"
    };

            return locations.Select(path => new {
                Path = path,
                Exists = System.IO.File.Exists(path)
            }).ToArray();
        }
        private string GetMimeType(string extension)
        {
            switch (extension.ToLowerInvariant())
            {
                case ".mp4": return "video/mp4";
                case ".avi": return "video/x-msvideo";
                case ".mov": return "video/quicktime";
                case ".mkv": return "video/x-matroska";
                case ".wmv": return "video/x-ms-wmv";
                case ".flv": return "video/x-flv";
                case ".webm": return "video/webm";
                default: return "application/octet-stream";
            }
        }


        /// <summary>
        /// 🔧 DEBUG: Testa la visibilità dei watermark su un video specifico
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> TestWatermarkVisibility(string videoPath, string outputPath)
        {
            videoPath = "\\\\itrom-fs-01\\Public\\DEPA\\Watermark\\video\\Test";
            outputPath = "";
            try
            {
                InitializeServiceIfNeeded();

                
                var networkCredential = new NetworkCredential(
                                "",
                                "",
                                "U"
                            );


                string result = "";
                using (new NetworkConnection(videoPath, networkCredential))
                {
                    //if (string.IsNullOrEmpty(videoPath) || !_videoWatermarkService.CheckVideoExists(videoPath))
                    //{
                    //    return Json(new { success = false, message = "Video file not found" });
                    //}

                    if (string.IsNullOrEmpty(outputPath))
                    {
                        outputPath = Path.Combine(Path.GetDirectoryName(videoPath),
                            $"test_watermark_{DateTime.Now:yyyyMMdd_HHmmss}.mp4");
                    }

                    // Processa i file video con credenziali di rete
                    result = await _videoWatermarkService.TestWatermarkVisibility(videoPath, outputPath);
                }
                // Esegui il test di visibilità
                

                return Json(new
                {
                    success = true,
                    message = result,
                    outputPath = outputPath,
                    instructions = "Check the output video - you should see 'TEST WATERMARK' text clearly visible in the center."
                });
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error testing watermark visibility: {ex.Message}");
                return Json(new { success = false, message = ex.Message });
            }
        }
        /// <summary>
        /// 🔧 DEBUG: Controller per debug watermark basato su directory (come il tuo TestWatermarkVisibility)
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> DebugWatermarkProcess(string videoPath, string outputPath = null)
        {
            try
            {
                Logger.Instance.Info("=== DEBUG WATERMARK PROCESS (DIRECTORY-BASED) CALLED ===");
                Logger.Instance.Info($"Input path: {videoPath}");

                InitializeServiceIfNeeded();

                if (string.IsNullOrEmpty(videoPath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "VideoPath è richiesto",
                        suggestion = "Fornisci il percorso della directory contenente i video o un singolo file video"
                    });
                }

                // Se outputPath non è fornito, crea uno automatico
                if (string.IsNullOrEmpty(outputPath))
                {
                    if (Directory.Exists(videoPath))
                    {
                        // È una directory - crea output nella stessa directory
                        outputPath = Path.Combine(videoPath, $"DEBUG_WATERMARK_OUTPUT_{DateTime.Now:yyyyMMdd_HHmmss}.mov");
                    }
                    else if (System.IO.File.Exists(videoPath))
                    {
                        // È un file singolo - crea output nella stessa directory del file
                        var dir = Path.GetDirectoryName(videoPath);
                        var nameWithoutExt = Path.GetFileNameWithoutExtension(videoPath);
                        var ext = Path.GetExtension(videoPath);
                        outputPath = Path.Combine(dir, $"{nameWithoutExt}_DEBUG_WATERMARK{ext}");
                    }
                    else
                    {
                        return Json(new
                        {
                            success = false,
                            message = "Percorso non valido - non è né un file né una directory esistente",
                            inputPath = videoPath
                        });
                    }
                }

                Logger.Instance.Info($"Output path: {outputPath}");

                // Esegui il debug approfondito
                string debugResult = await _videoWatermarkService.DebugWatermarkStepByStep(videoPath, outputPath);

                // Analizza i risultati per determinare il successo
                bool hasSuccessfulFiles = debugResult.Contains("SUCCESS: ") && debugResult.Contains("file(s) processed!");
                bool hasOutputFiles = debugResult.Contains("Output file created successfully");

                // Trova tutti i file di output creati
                var outputFiles = new List<string>();
                var lines = debugResult.Split('\n');

                foreach (var line in lines)
                {
                    if (line.Trim().StartsWith("Output: ") && line.Contains("DEBUG_WATERMARK"))
                    {
                        string outputFile = line.Substring(line.IndexOf("Output: ") + 8).Trim();
                        if (System.IO.File.Exists(outputFile))
                        {
                            outputFiles.Add(outputFile);
                        }
                    }
                }

                // Calcola statistiche
                int totalFilesFound = 0;
                int processedFiles = 0;
                int successfulFiles = 0;

                foreach (var line in lines)
                {
                    if (line.Contains("Found ") && line.Contains(" video files"))
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(line, @"Found (\d+) video files");
                        if (match.Success && int.TryParse(match.Groups[1].Value, out int found))
                        {
                            totalFilesFound = found;
                        }
                    }
                    else if (line.Contains("Files processed: "))
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(line, @"Files processed: (\d+)");
                        if (match.Success && int.TryParse(match.Groups[1].Value, out int processed))
                        {
                            processedFiles = processed;
                        }
                    }
                    else if (line.Contains("Successful conversions: "))
                    {
                        var match = System.Text.RegularExpressions.Regex.Match(line, @"Successful conversions: (\d+)");
                        if (match.Success && int.TryParse(match.Groups[1].Value, out int successful))
                        {
                            successfulFiles = successful;
                        }
                    }
                }

                return Json(new
                {
                    success = true,
                    debugCompleted = true,
                    debugLog = debugResult.Split('\n'),
                    statistics = new
                    {
                        totalFilesFound = totalFilesFound,
                        processedFiles = processedFiles,
                        successfulFiles = successfulFiles,
                        successRate = processedFiles > 0 ? Math.Round((successfulFiles * 100.0 / processedFiles), 1) : 0
                    },
                    outputFiles = outputFiles,
                    outputFileCount = outputFiles.Count,
                    hasSuccessfulProcessing = hasSuccessfulFiles,
                    watermarkSpecs = new
                    {
                        size = "400x150 pixels",
                        position = "Top-left corner (50,50)",
                        color = "Bright red background",
                        text = "SUPER VISIBLE TEST",
                        textColor = "White with black border",
                        opacity = "100% (completely opaque)"
                    },
                    instructions = outputFiles.Count > 0 ? new[]
                    {
                "✅ File(s) di output creati con successo!",
                "🔍 Apri i file con un player video (VLC, QuickTime, Windows Media Player)",
                "🎯 Cerca un RETTANGOLO ROSSO GIGANTE in alto a sinistra",
                "📱 Il watermark è 400x150 pixel - impossibile da non vedere!",
                "🎬 Se non lo vedi, potrebbe essere un problema del player video"
            } : new[]
                    {
                "❌ Nessun file di output creato",
                "🔍 Controlla il debug log per vedere dove si è bloccato",
                "🔧 Verifica che FFmpeg funzioni correttamente",
                "📂 Controlla i permessi di scrittura nella directory di output"
            },
                    troubleshooting = new
                    {
                        ifWatermarkNotVisible = new[]
                        {
                    "Prova diversi player video (VLC è il più affidabile)",
                    "Verifica che il file non sia corrotto",
                    "Controlla che il video non abbia contenuto che nasconde il watermark",
                    "Il watermark è in alto a sinistra - assicurati di guardare lì"
                },
                        ifFileNotCreated = new[]
                        {
                    "Verifica che FFmpeg sia installato correttamente",
                    "Controlla i permessi della directory di output",
                    "Assicurati che i file video di input non siano corrotti",
                    "Verifica che ci sia spazio sufficiente su disco"
                },
                        debugAnalysis = new[]
                        {
                    "Il debug log mostra ogni step del processo",
                    "Cerca le righe che iniziano con ❌ per trovare errori",
                    "Le righe con ✅ indicano step completati con successo",
                    "Il comando FFmpeg equivalente è mostrato per debug manuale"
                }
                    },
                    nextSteps = outputFiles.Count > 0 ? new[]
                    {
                $"1. Apri il/i file di output: {string.Join(", ", outputFiles.Take(3).Select(Path.GetFileName))}",
                "2. Controlla la presenza del watermark ROSSO in alto a sinistra",
                "3. Se visibile, il sistema funziona - il problema erano i template originali",
                "4. Se non visibile, potrebbe essere un problema del codec o del player"
            } : new[]
                    {
                "1. Esamina attentamente il debug log per trovare l'errore",
                "2. Verifica prima che FFmpeg funzioni con test semplici",
                "3. Controlla i permessi e lo spazio su disco",
                "4. Prova con un file video più piccolo per test"
            }
                });
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in DebugWatermarkProcess: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                return Json(new
                {
                    success = false,
                    debugCompleted = false,
                    message = $"Errore durante il debug: {ex.Message}",
                    inputPath = videoPath,
                    outputPath = outputPath,
                    errorType = ex.GetType().Name,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                });
            }
        }
        /// <summary>
        /// 🔧 DEBUG: Analizza i template watermark esistenti
        /// </summary>
        [HttpGet]
        public JsonResult OldAnalyzeWatermarkTemplates()
        {
            try
            {
                InitializeServiceIfNeeded();

                var templatesPath = HttpContext.Server.MapPath("~/Content/WatermarkTemplates");
                var analysis = new List<object>();

                var requiredTemplates = new[]
                {
            "default_1080p_with_central.png",
           // "default_1080p_no_central.png"
        };

                foreach (var templateName in requiredTemplates)
                {
                    var templatePath = Path.Combine(templatesPath, templateName);

                    if (System.IO.File.Exists(templatePath))
                    {
                        var fileInfo = new FileInfo(templatePath);

                        analysis.Add(new
                        {
                            name = templateName,
                            exists = true,
                            sizeKB = fileInfo.Length / 1024.0,
                            path = templatePath,
                            status = fileInfo.Length < 1000 ? "Too small - might be empty" :
                                    fileInfo.Length > 1000000 ? "Very large" : "Normal",
                            recommendation = fileInfo.Length < 1000 ?
                                "Replace with visible watermark PNG" :
                                "Template exists - check if visible in video"
                        });
                    }
                    else
                    {
                        analysis.Add(new
                        {
                            name = templateName,
                            exists = false,
                            sizeKB = 0,
                            path = templatePath,
                            status = "Missing",
                            recommendation = "Template will be auto-created on next watermark operation"
                        });
                    }
                }

                return Json(new
                {
                    success = true,
                    templatesPath = templatesPath,
                    templates = analysis,
                    instructions = new[]
                    {
                "Template files should be PNG images with visible content",
                "Recommended size: 200x60 to 400x120 pixels",
                "Use semi-transparent background (not completely transparent)",
                "Use contrasting colors (e.g., white text on dark background)",
                "Test templates will show 'TEST WATERMARK' text if auto-created"
            }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error analyzing templates: {ex.Message}");
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// 🔧 DEBUG: Crea template di test visibili
        /// </summary>
        /// <summary>
        /// 🔧 DEBUG: Crea template di test visibili usando Xabe.FFmpeg
        /// </summary>
        /// <summary>
        /// 🔧 DEBUG: Analizza i template watermark esistenti (versione corretta)
        /// </summary>
        /// /// <summary>
        /// 🔧 DEBUG: Analizza i template watermark esistenti (versione con nomi corretti)
        /// </summary>
        [HttpGet]
        public async Task<JsonResult> AnalyzeWatermarkTemplates()
        {
            try
            {
                Logger.Instance.Info("=== AnalyzeWatermarkTemplates endpoint called ===");

                InitializeServiceIfNeeded();

                var templatesPath = HttpContext.Server.MapPath("~/Content/WatermarkTemplates");
                var analysis = new List<object>();

                // 🎯 NOMI TEMPLATE CORRETTI
                var requiredTemplates = new[]
                {
            "default_1080p_central.png",  // Per video CHE HANNO watermark centrale
           // "default_1080p_no_central.png"       // Per video CHE NON HANNO watermark centrale
        };

                foreach (var templateName in requiredTemplates)
                {
                    var templatePath = Path.Combine(templatesPath, templateName);

                    if (System.IO.File.Exists(templatePath))
                    {
                        var fileInfo = new FileInfo(templatePath);

                        // Crea l'oggetto finale direttamente con tutte le proprietà
                        object templateAnalysis = new
                        {
                            name = templateName,
                            exists = true,
                            sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                            sizeBytes = fileInfo.Length,
                            path = templatePath,
                            lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                            status = GetTemplateStatus(fileInfo.Length),
                            recommendation = GetTemplateRecommendation(fileInfo.Length),
                            usage = GetTemplateUsage(templateName), // 🆕 AGGIUNTO: Spiega quando viene usato
                            width = (int?)null,
                            height = (int?)null,
                            pixelFormat = (string)null,
                            hasTransparency = (bool?)null,
                            ffmpegAnalysis = "⏳ Analisi in corso..."
                        };

                        // Se FFmpeg è disponibile, analizza anche le proprietà dell'immagine
                        if (_videoWatermarkService.IsFFmpegReady())
                        {
                            try
                            {
                                var mediaInfo = await FFmpeg.GetMediaInfo(templatePath);
                                var stream = mediaInfo.VideoStreams.FirstOrDefault();

                                if (stream != null)
                                {
                                    templateAnalysis = new
                                    {
                                        name = templateName,
                                        exists = true,
                                        sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                                        sizeBytes = fileInfo.Length,
                                        path = templatePath,
                                        lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                        status = GetTemplateStatus(fileInfo.Length),
                                        recommendation = GetTemplateRecommendation(fileInfo.Length),
                                        usage = GetTemplateUsage(templateName),
                                        width = (int?)stream.Width,
                                        height = (int?)stream.Height,
                                        pixelFormat = stream.PixelFormat,
                                        hasTransparency = stream.PixelFormat?.ToLower().Contains("rgba") == true,
                                        ffmpegAnalysis = "✅ Analizzato con FFmpeg"
                                    };
                                }
                                else
                                {
                                    templateAnalysis = new
                                    {
                                        name = templateName,
                                        exists = true,
                                        sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                                        sizeBytes = fileInfo.Length,
                                        path = templatePath,
                                        lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                        status = GetTemplateStatus(fileInfo.Length),
                                        recommendation = GetTemplateRecommendation(fileInfo.Length),
                                        usage = GetTemplateUsage(templateName),
                                        width = (int?)null,
                                        height = (int?)null,
                                        pixelFormat = (string)null,
                                        hasTransparency = (bool?)null,
                                        ffmpegAnalysis = "⚠️ Nessun stream video trovato"
                                    };
                                }
                            }
                            catch (Exception ex)
                            {
                                Logger.Instance.Warn($"Could not analyze template {templateName} with FFmpeg: {ex.Message}");

                                templateAnalysis = new
                                {
                                    name = templateName,
                                    exists = true,
                                    sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                                    sizeBytes = fileInfo.Length,
                                    path = templatePath,
                                    lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                    status = GetTemplateStatus(fileInfo.Length),
                                    recommendation = GetTemplateRecommendation(fileInfo.Length),
                                    usage = GetTemplateUsage(templateName),
                                    width = (int?)null,
                                    height = (int?)null,
                                    pixelFormat = (string)null,
                                    hasTransparency = (bool?)null,
                                    ffmpegAnalysis = $"❌ Errore: {ex.Message}"
                                };
                            }
                        }
                        else
                        {
                            templateAnalysis = new
                            {
                                name = templateName,
                                exists = true,
                                sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                                sizeBytes = fileInfo.Length,
                                path = templatePath,
                                lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                status = GetTemplateStatus(fileInfo.Length),
                                recommendation = GetTemplateRecommendation(fileInfo.Length),
                                usage = GetTemplateUsage(templateName),
                                width = (int?)null,
                                height = (int?)null,
                                pixelFormat = (string)null,
                                hasTransparency = (bool?)null,
                                ffmpegAnalysis = "⏭️ FFmpeg non disponibile"
                            };
                        }

                        analysis.Add(templateAnalysis);
                    }
                    else
                    {
                        // File non esistente
                        analysis.Add(new
                        {
                            name = templateName,
                            exists = false,
                            sizeKB = 0.0,
                            sizeBytes = 0L,
                            path = templatePath,
                            lastModified = "N/A",
                            status = "❌ File mancante",
                            recommendation = "Verrà creato automaticamente alla prossima operazione di watermarking",
                            usage = GetTemplateUsage(templateName),
                            width = (int?)null,
                            height = (int?)null,
                            pixelFormat = (string)null,
                            hasTransparency = (bool?)null,
                            ffmpegAnalysis = "⏭️ File non esistente"
                        });
                    }
                }

                // Calcola le statistiche
                var existingTemplates = analysis.Count(t => {
                    var dynamic_t = (dynamic)t;
                    return dynamic_t.exists;
                });

                var validTemplates = analysis.Count(t => {
                    var dynamic_t = (dynamic)t;
                    return dynamic_t.exists && dynamic_t.sizeBytes > 1000;
                });

                return Json(new
                {
                    success = true,
                    templatesPath = templatesPath,
                    ffmpegReady = _videoWatermarkService.IsFFmpegReady(),
                    analysisTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    templates = analysis,
                    summary = new
                    {
                        totalTemplates = requiredTemplates.Length,
                        existingTemplates = existingTemplates,
                        missingTemplates = requiredTemplates.Length - existingTemplates,
                        validTemplates = validTemplates
                    },
                    templateLogic = new  // 🆕 AGGIUNTO: Spiega la logica
                    {
                        rule1 = "Se video HA watermark centrale → usa 'withoutcentral.png'",
                        rule2 = "Se video NON HA watermark centrale → usa 'no_central.png'",
                        detection = "Il sistema analizza automaticamente ogni video per rilevare contenuto centrale"
                    },
                    instructions = new[]
                    {
                "📄 Template files should be PNG images with visible content",
                "📏 Recommended size: 200x60 to 400x120 pixels",
                "🎨 Use semi-transparent background (not completely transparent)",
                "🔤 Use contrasting colors (e.g., white text on dark background)",
                "🧪 Test templates will show 'TEST' text if auto-created",
                "⚡ Use CreateTestTemplates endpoint to generate visible test templates",
                "🎯 LOGIC: 'withoutcentral' for videos WITH central content, 'no_central' for videos WITHOUT central content"
            }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error analyzing templates: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                return Json(new
                {
                    success = false,
                    message = ex.Message,
                    errorType = ex.GetType().Name
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// 🆕 NUOVO: Spiega quando viene usato ciascun template
        /// </summary>
        private string GetTemplateUsage(string templateName)
        {
            if (templateName.Contains("withoutcentral"))
            {
                return "🎯 Usato quando il video HA già watermark centrale";
            }
            else if (templateName.Contains("no_central"))
            {
                return "🎯 Usato quando il video NON HA watermark centrale";
            }
            else
            {
                return "❓ Template sconosciuto";
            }
        }
        [HttpGet]
        public async Task<JsonResult> _AnalyzeWatermarkTemplates()
        {
            try
            {
                Logger.Instance.Info("=== AnalyzeWatermarkTemplates endpoint called ===");

                InitializeServiceIfNeeded();

                var templatesPath = HttpContext.Server.MapPath("~/Content/WatermarkTemplates");
                var analysis = new List<object>();

                var requiredTemplates = new[]
                {
            "default_1080p_with_central.png",
           // "default_1080p_no_central.png"
        };

                foreach (var templateName in requiredTemplates)
                {
                    var templatePath = Path.Combine(templatesPath, templateName);

                    if (System.IO.File.Exists(templatePath))
                    {
                        var fileInfo = new FileInfo(templatePath);

                        // 🔧 FIX: Crea l'oggetto finale direttamente con tutte le proprietà
                        object templateAnalysis = new
                        {
                            name = templateName,
                            exists = true,
                            sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                            sizeBytes = fileInfo.Length,
                            path = templatePath,
                            lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                            status = GetTemplateStatus(fileInfo.Length),
                            recommendation = GetTemplateRecommendation(fileInfo.Length),
                            // Proprietà FFmpeg (inizialmente null, verranno aggiornate se disponibili)
                            width = (int?)null,
                            height = (int?)null,
                            pixelFormat = (string)null,
                            hasTransparency = (bool?)null,
                            ffmpegAnalysis = "⏳ Analisi in corso..."
                        };

                        // Se FFmpeg è disponibile, analizza anche le proprietà dell'immagine
                        if (_videoWatermarkService.IsFFmpegReady())
                        {
                            try
                            {
                                var mediaInfo = await FFmpeg.GetMediaInfo(templatePath);
                                var stream = mediaInfo.VideoStreams.FirstOrDefault();

                                if (stream != null)
                                {
                                    // 🔧 FIX: Crea un nuovo oggetto con i dati FFmpeg
                                    templateAnalysis = new
                                    {
                                        name = templateName,
                                        exists = true,
                                        sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                                        sizeBytes = fileInfo.Length,
                                        path = templatePath,
                                        lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                        status = GetTemplateStatus(fileInfo.Length),
                                        recommendation = GetTemplateRecommendation(fileInfo.Length),
                                        width = (int?)stream.Width,
                                        height = (int?)stream.Height,
                                        pixelFormat = stream.PixelFormat,
                                        hasTransparency = stream.PixelFormat?.ToLower().Contains("rgba") == true,
                                        ffmpegAnalysis = "✅ Analizzato con FFmpeg"
                                    };
                                }
                                else
                                {
                                    // Stream non trovato
                                    templateAnalysis = new
                                    {
                                        name = templateName,
                                        exists = true,
                                        sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                                        sizeBytes = fileInfo.Length,
                                        path = templatePath,
                                        lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                        status = GetTemplateStatus(fileInfo.Length),
                                        recommendation = GetTemplateRecommendation(fileInfo.Length),
                                        width = (int?)null,
                                        height = (int?)null,
                                        pixelFormat = (string)null,
                                        hasTransparency = (bool?)null,
                                        ffmpegAnalysis = "⚠️ Nessun stream video trovato"
                                    };
                                }
                            }
                            catch (Exception ex)
                            {
                                Logger.Instance.Warn($"Could not analyze template {templateName} with FFmpeg: {ex.Message}");

                                // Errore nell'analisi FFmpeg
                                templateAnalysis = new
                                {
                                    name = templateName,
                                    exists = true,
                                    sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                                    sizeBytes = fileInfo.Length,
                                    path = templatePath,
                                    lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                    status = GetTemplateStatus(fileInfo.Length),
                                    recommendation = GetTemplateRecommendation(fileInfo.Length),
                                    width = (int?)null,
                                    height = (int?)null,
                                    pixelFormat = (string)null,
                                    hasTransparency = (bool?)null,
                                    ffmpegAnalysis = $"❌ Errore: {ex.Message}"
                                };
                            }
                        }
                        else
                        {
                            // FFmpeg non disponibile
                            templateAnalysis = new
                            {
                                name = templateName,
                                exists = true,
                                sizeKB = Math.Round(fileInfo.Length / 1024.0, 1),
                                sizeBytes = fileInfo.Length,
                                path = templatePath,
                                lastModified = fileInfo.LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss"),
                                status = GetTemplateStatus(fileInfo.Length),
                                recommendation = GetTemplateRecommendation(fileInfo.Length),
                                width = (int?)null,
                                height = (int?)null,
                                pixelFormat = (string)null,
                                hasTransparency = (bool?)null,
                                ffmpegAnalysis = "⏭️ FFmpeg non disponibile"
                            };
                        }

                        analysis.Add(templateAnalysis);
                    }
                    else
                    {
                        // File non esistente
                        analysis.Add(new
                        {
                            name = templateName,
                            exists = false,
                            sizeKB = 0.0,
                            sizeBytes = 0L,
                            path = templatePath,
                            lastModified = "N/A",
                            status = "❌ File mancante",
                            recommendation = "Verrà creato automaticamente alla prossima operazione di watermarking",
                            width = (int?)null,
                            height = (int?)null,
                            pixelFormat = (string)null,
                            hasTransparency = (bool?)null,
                            ffmpegAnalysis = "⏭️ File non esistente"
                        });
                    }
                }

                // Calcola le statistiche in modo sicuro
                var existingTemplates = analysis.Count(t => {
                    var dynamic_t = (dynamic)t;
                    return dynamic_t.exists;
                });

                var validTemplates = analysis.Count(t => {
                    var dynamic_t = (dynamic)t;
                    return dynamic_t.exists && dynamic_t.sizeBytes > 1000;
                });

                return Json(new
                {
                    success = true,
                    templatesPath = templatesPath,
                    ffmpegReady = _videoWatermarkService.IsFFmpegReady(),
                    analysisTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    templates = analysis,
                    summary = new
                    {
                        totalTemplates = requiredTemplates.Length,
                        existingTemplates = existingTemplates,
                        missingTemplates = requiredTemplates.Length - existingTemplates,
                        validTemplates = validTemplates
                    },
                    instructions = new[]
                    {
                "📄 Template files should be PNG images with visible content",
                "📏 Recommended size: 200x60 to 400x120 pixels",
                "🎨 Use semi-transparent background (not completely transparent)",
                "🔤 Use contrasting colors (e.g., white text on dark background)",
                "🧪 Test templates will show 'TEST' text if auto-created",
                "⚡ Use CreateTestTemplates endpoint to generate visible test templates"
            }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error analyzing templates: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                return Json(new
                {
                    success = false,
                    message = ex.Message,
                    errorType = ex.GetType().Name
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// Determina lo stato di un template basandosi sulla dimensione del file
        /// </summary>
        private string GetTemplateStatus(long fileSizeBytes)
        {
            if (fileSizeBytes < 500)
                return "❌ Troppo piccolo - probabilmente vuoto";
            else if (fileSizeBytes < 1000)
                return "⚠️ Molto piccolo - potrebbe essere trasparente";
            else if (fileSizeBytes < 10000)
                return "✅ Dimensione normale";
            else if (fileSizeBytes < 100000)
                return "📈 Dimensione grande";
            else
                return "📊 Molto grande - potrebbe essere troppo dettagliato";
        }

        /// <summary>
        /// Fornisce raccomandazioni basandosi sulla dimensione del template
        /// </summary>
        private string GetTemplateRecommendation(long fileSizeBytes)
        {
            if (fileSizeBytes < 1000)
                return "Sostituisci con un template PNG visibile con sfondo semi-trasparente";
            else if (fileSizeBytes > 100000)
                return "Considera di ridurre le dimensioni per migliori performance";
            else
                return "Template sembra valido - testa la visibilità nel video";
        }
        /// <summary>
        /// 🔧 DEBUG: Crea template di test visibili usando Xabe.FFmpeg
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> CreateTestTemplates()
        {
            try
            {
                Logger.Instance.Info("=== CreateTestTemplates endpoint called ===");

                InitializeServiceIfNeeded();

                if (!_videoWatermarkService.IsFFmpegReady())
                {
                    return Json(new
                    {
                        success = false,
                        message = "FFmpeg non è disponibile. Impossibile creare template di test.",
                        suggestion = "Verificare l'installazione di FFmpeg o attendere il download automatico.",
                        troubleshooting = new[]
                        {
                    "1. Controllare che FFmpeg sia installato nel sistema",
                    "2. Verificare che il download automatico sia completato",
                    "3. Controllare i permessi della directory bin/FFmpeg",
                    "4. Riavviare l'applicazione se necessario"
                }
                    });
                }

                // Usa il nuovo metodo asincrono del service
                var createdTemplates = await _videoWatermarkService.CreateTestTemplatesAsync();

                if (createdTemplates != null && createdTemplates.Count > 0)
                {
                    Logger.Instance.Info($"Successfully created {createdTemplates.Count} test templates via controller");

                    return Json(new
                    {
                        success = true,
                        message = $"Creati {createdTemplates.Count} template di test con successo",
                        createdTemplates = createdTemplates,
                        templatesPath = HttpContext.Server.MapPath("~/Content/WatermarkTemplates"),
                        details = new
                        {
                            totalCreated = createdTemplates.Count,
                            templateNames = createdTemplates,
                            creationTime = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                        },
                        instructions = new[]
                        {
                    "✅ Template di test creati con testo 'TEST' visibile",
                    "🎯 I template dovrebbero essere chiaramente visibili nei video",
                    "🔄 Riprova ad applicare il watermark a un video di test",
                    "🎨 Se funziona, sostituisci i template con i tuoi design",
                    "⚠️  Assicurati che i tuoi template NON siano completamente trasparenti"
                },
                        nextSteps = new
                        {
                            step1 = new
                            {
                                action = "Testa il watermarking su un video",
                                description = "Usa un video di test per verificare la visibilità"
                            },
                            step2 = new
                            {
                                action = "Verifica che il testo 'TEST' sia visibile",
                                description = "Il watermark dovrebbe apparire chiaramente nel video"
                            },
                            step3 = new
                            {
                                action = "Se visibile, sostituisci con i tuoi PNG",
                                description = "Sostituisci i template di test con i tuoi design"
                            },
                            step4 = new
                            {
                                action = "Usa colori contrastanti e sfondo semi-trasparente",
                                description = "Per garantire la visibilità ottimale"
                            }
                        },
                        templateSpecs = new
                        {
                            recommendedSize = "200x60 to 400x120 pixels",
                            backgroundColor = "Semi-transparent (alpha 0.7-0.9)",
                            textColor = "High contrast (white on dark or dark on light)",
                            fileFormat = "PNG with transparency support",
                            maxFileSize = "< 100KB for better performance"
                        }
                    });
                }
                else
                {
                    Logger.Instance.Error("No test templates were created");

                    return Json(new
                    {
                        success = false,
                        message = "Nessun template di test è stato creato",
                        templatesPath = HttpContext.Server.MapPath("~/Content/WatermarkTemplates"),
                        possibleCauses = new[]
                        {
                    "FFmpeg non configurato correttamente",
                    "Problemi di permessi sulla directory template",
                    "Errori durante la generazione delle immagini",
                    "Directory template non accessibile",
                    "Spazio disco insufficiente"
                },
                        troubleshooting = new
                        {
                            immediate = new[]
                            {
                        "Controllare i log del server per errori specifici",
                        "Verificare che la directory Content/WatermarkTemplates esista",
                        "Controllare i permessi di scrittura sulla directory"
                    },
                            advanced = new[]
                            {
                        "Testare FFmpeg manualmente: ffmpeg -version",
                        "Verificare lo spazio disco disponibile",
                        "Controllare le policy di sicurezza del server"
                    }
                        },
                        suggestion = "Controlla i log del server per dettagli specifici sugli errori"
                    });
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in CreateTestTemplates controller: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                return Json(new
                {
                    success = false,
                    message = $"Errore durante la creazione dei template: {ex.Message}",
                    errorType = ex.GetType().Name,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    troubleshooting = new
                    {
                        commonSolutions = new[]
                        {
                    "Verificare che FFmpeg sia installato e funzionante",
                    "Controllare i permessi della directory Content/WatermarkTemplates",
                    "Riavviare l'applicazione web",
                    "Verificare lo spazio disco disponibile"
                },
                        diagnosticSteps = new[]
                        {
                    "1. Testare GET /Watermark/AnalyzeWatermarkTemplates",
                    "2. Controllare GET /Watermark/GetFFmpegStatus",
                    "3. Verificare i log dell'applicazione",
                    "4. Testare FFmpeg manualmente dal server"
                }
                    },
                    suggestion = "Verifica che FFmpeg sia installato e che la directory Content/WatermarkTemplates sia accessibile",
                    supportInfo = new
                    {
                        logLocation = "Controllare i log dell'applicazione per dettagli completi",
                        requiredPermissions = "L'applicazione deve avere accesso in scrittura a Content/WatermarkTemplates",
                        ffmpegRequirement = "FFmpeg deve essere installato e accessibile"
                    }
                });
            }
        }

        /// <summary>
        /// 🔧 DEBUG: Endpoint per verificare lo stato di FFmpeg
        /// </summary>
        [HttpGet]
        public JsonResult GetFFmpegStatus()
        {
            try
            {
                InitializeServiceIfNeeded();

                bool isReady = _videoWatermarkService.IsFFmpegReady();

                return Json(new
                {
                    ready = isReady,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    message = isReady ? "FFmpeg is ready and configured" : "FFmpeg not available",
                    ffmpegPath = HttpContext.Server.MapPath("~/bin/FFmpeg"),
                    status = isReady ? "✅ Operativo" : "❌ Non disponibile",
                    capabilities = isReady ? new[]
                    {
                "✅ Creazione template",
                "✅ Analisi video",
                "✅ Applicazione watermark",
                "✅ Conversione formati"
            } : new[]
                    {
                "❌ Creazione template non disponibile",
                "❌ Analisi video limitata",
                "❌ Watermarking non funzionante"
            }
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error checking FFmpeg status: {ex.Message}");
                return Json(new
                {
                    ready = false,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
                    message = $"FFmpeg initialization error: {ex.Message}",
                    error = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// 🔧 DEBUG: Endpoint per ottenere informazioni complete sui template
        /// </summary>
        [HttpGet]
        public JsonResult GetTemplateInfo()
        {
            try
            {
                var templatesPath = HttpContext.Server.MapPath("~/Content/WatermarkTemplates");

                var info = new
                {
                    templatesDirectory = templatesPath,
                    directoryExists = Directory.Exists(templatesPath),
                    requiredTemplates = new[]
                    {
                "default_1080p_with_central.png",
               // "default_1080p_no_central.png"
            },
                    currentFiles = Directory.Exists(templatesPath) ?
                        Directory.GetFiles(templatesPath, "*.png").Select(f => new {
                            name = Path.GetFileName(f),
                            path = f,
                            sizeKB = Math.Round(new FileInfo(f).Length / 1024.0, 1),
                            lastModified = new FileInfo(f).LastWriteTime.ToString("yyyy-MM-dd HH:mm:ss")
                        }).ToArray() : new object[0],
                    permissions = new
                    {
                        canRead = Directory.Exists(templatesPath),
                        canWrite = CanWriteToDirectory(templatesPath)
                    },
                    recommendations = new[]
                    {
                "I template devono essere file PNG con contenuto visibile",
                "Dimensioni raccomandate: 200x60 - 400x120 pixel",
                "Usa sfondi semi-trasparenti (alpha 0.7-0.9)",
                "Usa colori contrastanti per il testo",
                "Evita template completamente trasparenti"
            }
                };

                return Json(info, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    error = ex.Message,
                    timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss")
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// Verifica se è possibile scrivere in una directory
        /// </summary>
        private bool CanWriteToDirectory(string directoryPath)
        {
            try
            {
                if (!Directory.Exists(directoryPath))
                {
                    Directory.CreateDirectory(directoryPath);
                }

                var testFile = Path.Combine(directoryPath, $"test_write_{Guid.NewGuid()}.tmp");
                System.IO.File.WriteAllText(testFile, "test");
                System.IO.File.Delete(testFile);
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}