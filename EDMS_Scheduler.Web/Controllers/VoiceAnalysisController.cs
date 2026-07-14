using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Web.Infrastructure;
using Microsoft.ML.OnnxRuntime;
using Newtonsoft.Json;
using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Threading.Tasks;
using System.Web;
using System.Web.Mvc;
using System.Web.Optimization;

using System.Net.Http;
namespace EDMS_Scheduler.Web.Controllers
{


    public class VoiceAnalysisController : Controller
    {
        private const string API_BASE_URL = "http://localhost:15100/api/SpeakerVerification";
        // Allowed audio file extensions
        private readonly string[] _audioExtensions = { ".wav", ".mp3", ".m4a", ".flac", ".ogg", ".wma", ".aac" };

        // In-memory storage for analysis jobs (consider using a database or cache in production)
        private static Dictionary<string, AnalysisJob> _analysisJobs = new Dictionary<string, AnalysisJob>();
        // Store processing status in memory (use Redis/DB for production)
        private static ConcurrentDictionary<string, ProcessingStatus> _processingJobs =
            new ConcurrentDictionary<string, ProcessingStatus>();

        // Helper methods to get paths
        private string GetUploadPath()
        {
            return Server.MapPath("~/App_Data/VoiceUploads");
        }

        private string GetModelPath()
        {
            return Server.MapPath("~/App_Data/Models/speaker_verification.onnx");
        }
        /// <summary>
        /// Analyze voice similarity using internal API
        /// </summary>
        [HttpPost]
        public async Task<JsonResult> AnalyzeWithAPI()
        {
            Logger.Instance.Info($"AnalyzeWithAPI Start");
            try
            {
                // Read JSON from request body
                var json = new StreamReader(Request.InputStream).ReadToEnd();
                var data = JsonConvert.DeserializeObject<AnalysisRequest>(json);

                // Validate request
                if (string.IsNullOrWhiteSpace(data.OriginalFilePath))
                {
                    Logger.Instance.Error($"AnalyzeWithAPI Original file path is required");
                    return Json(new { success = false, errorMessage = "Original file path is required" });
                }

                if (data.selectedDubberFiles == null || data.selectedDubberFiles.Count == 0)
                {
                    Logger.Instance.Error($" least one dubber file must be selected");
                    return Json(new { success = false, errorMessage = "At least one dubber file must be selected" });
                }

                // Check if original file exists
                if (!System.IO.File.Exists(data.OriginalFilePath))
                {
                    Logger.Instance.Error($" Original file does not exist");
                    return Json(new { success = false, errorMessage = "Original file does not exist" });
                }

                // Build full paths for selected dubbers
                var sampleAudioPaths = new List<string>();
                foreach (var dubberFileName in data.selectedDubberFiles)
                {
                    var fullPath = Path.Combine(data.DubbersFolderPath, dubberFileName);
                    if (System.IO.File.Exists(fullPath))
                    {
                        sampleAudioPaths.Add(fullPath);
                    }
                }

                if (sampleAudioPaths.Count == 0)
                {
                    Logger.Instance.Error($" None of the selected dubber files exist");

                    return Json(new { success = false, errorMessage = "None of the selected dubber files exist" });
                }
                //Logger.Instance.Info($" None of the selected dubber files exist");

                Logger.Instance.Info($"Calling API: {API_BASE_URL}/compare");
                Logger.Instance.Info($"Original: {data.OriginalFilePath}");
                Logger.Instance.Info($"Samples: {sampleAudioPaths.Count} files");

                // Prepare API request
                var apiRequest = new
                {
                    originalAudioPath = data.OriginalFilePath,
                    sampleAudioPaths = sampleAudioPaths
                };

                // Call the internal API
                using (var httpClient = new HttpClient())
                {
                    httpClient.Timeout = TimeSpan.FromMinutes(60); // Long timeout for audio processing
                    Logger.Instance.Info($"Calling API start");

                    var jsonContent = JsonConvert.SerializeObject(apiRequest);

                    var content = new StringContent(jsonContent, System.Text.Encoding.UTF8, "application/json");
                    Logger.Instance.Info($"Calling API start at {DateTime.Now}");
                    var response = await httpClient.PostAsync($"{"http://localhost:15100/api/SpeakerVerification"}/compare", content);
                    Logger.Instance.Info($"API responded at {DateTime.Now}");

                    Logger.Instance.Info($"response.IsSuccessStatusCode {response.StatusCode}");
                    if (response.IsSuccessStatusCode)
                    {
                        var responseContent = await response.Content.ReadAsStringAsync();

                        System.Diagnostics.Debug.WriteLine("API call successful");

                        // Parse and return the response
                        //var apiResponse = JsonConvert.DeserializeObject<dynamic>(responseContent);
                        var apiResponse = JsonConvert.DeserializeObject<SpeakerComparisonResponse>(responseContent);
                        Logger.Instance.Info($"Deserialized {apiResponse.Results?.Count ?? 0} results");

                        return Json(apiResponse);
                    }
                    else
                    {
                        var errorContent = await response.Content.ReadAsStringAsync();

                        System.Diagnostics.Debug.WriteLine($"API error: {response.StatusCode} - {errorContent}");

                        return Json(new
                        {
                            success = false,
                            errorMessage = $"API Error ({response.StatusCode}): {errorContent}"
                        });
                    }
                }
            }
            catch (TaskCanceledException ex)
            {
                string message = ex.InnerException!= null && string.IsNullOrEmpty(ex.InnerException.Message) ? ex.InnerException.Message : ex.Message;
                Logger.Instance.Error($"AnalyzeWithAPI API timeout {message}");
                System.Diagnostics.Debug.WriteLine($"API timeout: {message}");
                return Json(new
                {
                    success = false,
                    errorMessage = $"Request timeout. The analysis is taking too long. {message}"
                });
            }
            catch (HttpRequestException ex)
            {
                string message = ex.InnerException != null && string.IsNullOrEmpty(ex.InnerException.Message) ? ex.InnerException.Message : ex.Message;

                System.Diagnostics.Debug.WriteLine($"HTTP error:  {message}");
                Logger.Instance.Error($"AnalyzeWithAPI HTTP error {message}");
                return Json(new
                {
                    success = false,
                    errorMessage = $"Error connecting to API: {message}"
                });
            }
            catch (Exception ex)
            {
                string message = ex.InnerException != null && string.IsNullOrEmpty(ex.InnerException.Message) ? ex.InnerException.Message : ex.Message;


                Logger.Instance.Error($"AnalyzeWithAPI Error {message}");

                System.Diagnostics.Debug.WriteLine($"Error: {message}");
                System.Diagnostics.Debug.WriteLine($"StackTrace: {ex.StackTrace}");

                return Json(new
                {
                    success = false,
                    errorMessage = $"Error: {message}"
                });
            }
        }
        // GET: /VoiceAnalysis
        public ActionResult Index()
        {
            try
            {
                // Ensure directories exist
                var uploadPath = GetUploadPath();
                if (!Directory.Exists(uploadPath))
                    Directory.CreateDirectory(uploadPath);
            }
            catch (Exception)
            {

                throw;
            }
            

            return View();
        }

        // POST: Upload original voice file
        [HttpPost]
        public JsonResult UploadOriginal(HttpPostedFileBase originalFile)
        {
            try
            {
                if (originalFile == null || originalFile.ContentLength == 0)
                {
                    return Json(new { success = false, message = "No file uploaded" });
                }

                // Validate file extension
                var allowedExtensions = new[] { ".wav", ".mp3", ".m4a", ".flac", ".ogg" };
                var extension = Path.GetExtension(originalFile.FileName).ToLower();

                if (!allowedExtensions.Contains(extension))
                {
                    return Json(new { success = false, message = "Invalid file format. Allowed: WAV, MP3, M4A, FLAC, OGG" });
                }

                // Save file
                var uploadPath = GetUploadPath();
                var originalFolder = Path.Combine(uploadPath, "Original");
                if (!Directory.Exists(originalFolder))
                    Directory.CreateDirectory(originalFolder);

                var fileName = $"original_{DateTime.Now:yyyyMMddHHmmss}{extension}";
                var filePath = Path.Combine(originalFolder, fileName);

                originalFile.SaveAs(filePath);

                return Json(new { success = true, filePath = fileName, message = "Original file uploaded successfully" });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }

        // POST: Upload dubber voice files
        [HttpPost]
        public JsonResult UploadDubbers(HttpPostedFileBase[] dubberFiles)
        {
            try
            {
                if (dubberFiles == null || dubberFiles.Length == 0)
                {
                    return Json(new { success = false, message = "No dubber files uploaded" });
                }

                var uploadPath = GetUploadPath();
                var dubbersFolder = Path.Combine(uploadPath, "Dubbers");
                if (!Directory.Exists(dubbersFolder))
                    Directory.CreateDirectory(dubbersFolder);

                var uploadedFiles = new List<string>();
                var allowedExtensions = new[] { ".wav", ".mp3", ".m4a", ".flac", ".ogg" };

                foreach (var file in dubberFiles)
                {
                    if (file != null && file.ContentLength > 0)
                    {
                        var extension = Path.GetExtension(file.FileName).ToLower();

                        if (!allowedExtensions.Contains(extension))
                            continue;

                        var fileName = Path.GetFileName(file.FileName);
                        var filePath = Path.Combine(dubbersFolder, fileName);

                        file.SaveAs(filePath);
                        uploadedFiles.Add(fileName);
                    }
                }

                return Json(new
                {
                    success = true,
                    count = uploadedFiles.Count,
                    files = uploadedFiles,
                    message = $"{uploadedFiles.Count} dubber files uploaded successfully"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = $"Error: {ex.Message}" });
            }
        }
        // POST: Upload ALL files at once
        [HttpPost]
        public JsonResult UploadAllFiles(HttpPostedFileBase[] files)
        {
            try
            {
                if (files == null || files.Length == 0)
                {
                    return Json(new { success = false, message = "No files uploaded" });
                }

                var uploadPath = GetUploadPath();
                if (!Directory.Exists(uploadPath))
                    Directory.CreateDirectory(uploadPath);

                var uploadedFiles = new List<string>();
                var allowedExtensions = new[] { ".wav", ".mp3", ".m4a", ".aac", ".wma" };

                foreach (var file in files)
                {
                    if (file != null && file.ContentLength > 0)
                    {
                        var extension = Path.GetExtension(file.FileName).ToLower();
                        if (!allowedExtensions.Contains(extension)) continue;

                        var fileName = Path.GetFileName(file.FileName);
                        var filePath = Path.Combine(uploadPath, fileName);

                        file.SaveAs(filePath);
                        uploadedFiles.Add(fileName);
                    }
                }

                return Json(new
                {
                    success = true,
                    files = uploadedFiles,
                    message = $"{uploadedFiles.Count} files uploaded"
                });
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message });
            }
        }



        // GET: List files in folder
        //[HttpGet]
        //public JsonResult GetFilesFromFolder(string folderPath)
        //{
        //    try
        //    {
        //        if (string.IsNullOrEmpty(folderPath) || !Directory.Exists(folderPath))
        //        {
        //            return Json(new { success = false, message = "Folder not found" }, JsonRequestBehavior.AllowGet);
        //        }

        //        var allowedExtensions = new[] { ".wav", ".mp3", ".m4a", ".aac", ".wma" };
        //        var files = Directory.GetFiles(folderPath)
        //            .Where(f => allowedExtensions.Contains(Path.GetExtension(f).ToLower()))
        //            .Select(f => Path.GetFileName(f))
        //            .ToList();

        //        if (!files.Any())
        //        {
        //            return Json(new { success = false, message = "No audio files found in folder" }, JsonRequestBehavior.AllowGet);
        //        }

        //        return Json(new
        //        {
        //            success = true,
        //            files = files,
        //            count = files.Count
        //        }, JsonRequestBehavior.AllowGet);
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
        //    }
        //}
        /// <summary>
        /// Get list of audio files from a folder
        /// </summary>
        [HttpGet]
        public JsonResult GetFilesFromFolder(string folderPath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(folderPath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Folder path is required"
                    }, JsonRequestBehavior.AllowGet);
                }

                if (!Directory.Exists(folderPath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Folder does not exist"
                    }, JsonRequestBehavior.AllowGet);
                }

                var audioFiles = Directory.GetFiles(folderPath)
                    .Where(f => _audioExtensions.Contains(Path.GetExtension(f).ToLower()))
                    .Select(f => Path.GetFileName(f))
                    .OrderBy(f => f)
                    .ToList();

                if (audioFiles.Count == 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "No audio files found in the specified folder"
                    }, JsonRequestBehavior.AllowGet);
                }

                return Json(new
                {
                    success = true,
                    files = audioFiles,
                    count = audioFiles.Count
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error loading files: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet]
        public ActionResult CheckPlatform()
        {
            var isX64 = Environment.Is64BitProcess;
            var isX64OS = Environment.Is64BitOperatingSystem;
            var dllPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "onnxruntime.dll");
            var dllExists = System.IO.File.Exists(dllPath);
            var dllSize = dllExists ? new FileInfo(dllPath).Length / 1024 / 1024 : 0;

            return Json(new
            {
                process = isX64 ? "x64" : "x86",
                os = isX64OS ? "x64" : "x86",
                dllExists = dllExists,
                dllPath = dllPath,
                dllSizeMB = dllSize,
                basePath = AppDomain.CurrentDomain.BaseDirectory
            }, JsonRequestBehavior.AllowGet);
        }

        /// <summary>
        /// Serve audio file with streaming support (HTTP Range requests)
        /// </summary>
        [HttpGet]
        public ActionResult GetAudioFile(string filePath)
        {
            try
            {
                if (string.IsNullOrEmpty(filePath) || !System.IO.File.Exists(filePath))
                {
                    return HttpNotFound("Audio file not found");
                }

                var fileInfo = new FileInfo(filePath);
                var fileStream = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.Read);

                // Detect MIME type based on extension
                string mimeType = GetMimeType(Path.GetExtension(filePath));

                // Get Range header from request
                string rangeHeader = Request.Headers["Range"];

                if (!string.IsNullOrEmpty(rangeHeader))
                {
                    // Handle Range request for streaming
                    return HandleRangeRequest(fileStream, fileInfo.Length, rangeHeader, mimeType);
                }
                else
                {
                    // Return full file
                    Response.AddHeader("Accept-Ranges", "bytes");
                    Response.AddHeader("Content-Length", fileInfo.Length.ToString());
                    return File(fileStream, mimeType);
                }
            }
            catch (Exception ex)
            {
                return new HttpStatusCodeResult(500, "Error serving audio file: " + ex.Message);
            }
        }

        /// <summary>
        /// Handle HTTP Range request for audio streaming
        /// </summary>
        private ActionResult HandleRangeRequest(FileStream fileStream, long fileSize, string rangeHeader, string mimeType)
        {
            try
            {
                // Parse Range header (format: "bytes=start-end")
                var range = rangeHeader.Replace("bytes=", "").Split('-');
                long start = long.Parse(range[0]);
                long end = range.Length > 1 && !string.IsNullOrEmpty(range[1])
                    ? long.Parse(range[1])
                    : fileSize - 1;

                // Validate range
                if (start > end || start < 0 || end >= fileSize)
                {
                    return new HttpStatusCodeResult(416, "Requested Range Not Satisfiable");
                }

                long contentLength = end - start + 1;

                // Set response headers for partial content
                Response.StatusCode = 206; // Partial Content
                Response.AddHeader("Content-Range", $"bytes {start}-{end}/{fileSize}");
                Response.AddHeader("Accept-Ranges", "bytes");
                Response.AddHeader("Content-Length", contentLength.ToString());
                Response.ContentType = mimeType;

                // Seek to start position
                fileStream.Seek(start, SeekOrigin.Begin);

                // Create a limited stream for the range
                var limitedStream = new LimitedStream(fileStream, contentLength);

                return File(limitedStream, mimeType);
            }
            catch (Exception ex)
            {
                fileStream?.Dispose();
                return new HttpStatusCodeResult(500, "Error processing range request: " + ex.Message);
            }
        }

        /// <summary>
        /// Get MIME type from file extension
        /// </summary>
        private string GetMimeType(string extension)
        {
            switch (extension.ToLower())
            {
                case ".mp3":
                    return "audio/mpeg";
                case ".wav":
                    return "audio/wav";
                case ".ogg":
                    return "audio/ogg";
                case ".m4a":
                    return "audio/mp4";
                case ".aac":
                    return "audio/aac";
                case ".flac":
                    return "audio/flac";
                default:
                    return "application/octet-stream";
            }
        }

      


        /// <summary>
        /// Start voice similarity analysis
        /// </summary>
        [HttpPost]
        public JsonResult StartAnalysis()
        {

            try
            {
                // Read JSON from request body
                var json = new StreamReader(Request.InputStream).ReadToEnd();
                var data = JsonConvert.DeserializeObject<AnalysisRequest>(json);

                // Validate request
                if (string.IsNullOrWhiteSpace(data.OriginalFilePath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Original file path is required"
                    });
                }

                if (string.IsNullOrWhiteSpace(data.DubbersFolderPath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Dubbers folder path is required"
                    });
                }

                if (data.selectedDubberFiles == null || data.selectedDubberFiles.Count == 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "At least one dubber must be selected"
                    });
                }

                // Check if original file exists
                if (!System.IO.File.Exists(data.OriginalFilePath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Original file does not exist"
                    });
                }

                // Check if dubbers folder exists
                if (!Directory.Exists(data.DubbersFolderPath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Dubbers folder does not exist"
                    });
                }

                // Build full paths for selected dubbers
                var dubberFilePaths = new Dictionary<string, string>();
                foreach (var dubberFileName in data.selectedDubberFiles)
                {
                    var fullPath = Path.Combine(data.DubbersFolderPath, dubberFileName);
                    if (System.IO.File.Exists(fullPath))
                    {
                        var dubberName = Path.GetFileNameWithoutExtension(dubberFileName);
                        dubberFilePaths[dubberName] = fullPath;
                    }
                }

                if (dubberFilePaths.Count == 0)
                {
                    return Json(new
                    {
                        success = false,
                        message = "None of the selected dubber files exist"
                    });
                }

                // Create new analysis job
                var jobId = Guid.NewGuid().ToString();
                var job = new AnalysisJob
                {
                    JobId = jobId,
                    OriginalFilePath = data.OriginalFilePath,
                    DubberFiles = dubberFilePaths,
                    Status = "processing",
                    Progress = 0,
                    StartTime = DateTime.Now
                };

                _analysisJobs[jobId] = job;
                       var status = new ProcessingStatus
                       {
                           JobId = jobId,
                           Status = "processing",
                           Progress = 0,
                           StartTime = DateTime.Now,
                           TotalDubbers = dubberFilePaths.Count
                       };

                // Start analysis in background
                System.Threading.Tasks.Task.Run(() => ProcessAnalysis(jobId));

                //        // Start processing
                //        var jobId = Guid.NewGuid().ToString();
                //        var modelPath = GetModelPath();

                //        var status = new ProcessingStatus
                //        {
                //            JobId = jobId,
                //            Status = "processing",
                //            Progress = 0,
                //            StartTime = DateTime.Now,
                //            TotalDubbers = dubberFiles.Count
                //        };

                //        _processingJobs[jobId] = status;

                //        Task.Run(() => ProcessVoiceAnalysisOptimized(jobId, originalPath, dubberFiles, modelPath));

                //        return Json(new { success = true, jobId = jobId });

                return Json(new
                {
                    success = true,
                    jobId = jobId,
                    message = "Analysis started successfully"
                });
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error starting analysis: " + ex.Message
                });
            }
        }
        // POST: Start analysis
        //[HttpPost]
        //public JsonResult StartAnalysis()
        //{
        //    try
        //    {
        //        var json = new System.IO.StreamReader(Request.InputStream).ReadToEnd();
        //        var data = Newtonsoft.Json.JsonConvert.DeserializeObject<dynamic>(json);

        //        string folderPath = data.folderPath;
        //        string originalFileName = data.originalFileName;

        //        if (!Directory.Exists(folderPath))
        //        {
        //            return Json(new { success = false, message = "Folder not found" });
        //        }

        //        var originalPath = Path.Combine(folderPath, originalFileName);
        //        if (!System.IO.File.Exists(originalPath))
        //        {
        //            return Json(new { success = false, message = "Original file not found" });
        //        }

        //        // Get all other files as dubbers
        //        var allowedExtensions = new[] { ".wav", ".mp3", ".m4a", ".aac", ".wma" };
        //        var allFiles = Directory.GetFiles(folderPath)
        //            .Where(f => allowedExtensions.Contains(Path.GetExtension(f).ToLower()))
        //            .ToList();

        //        var dubberFiles = new Dictionary<string, string>();
        //        foreach (var file in allFiles)
        //        {
        //            var fileName = Path.GetFileName(file);
        //            if (fileName != originalFileName)
        //            {
        //                var dubberName = Path.GetFileNameWithoutExtension(fileName);
        //                dubberFiles[dubberName] = file;
        //            }
        //        }

        //        if (!dubberFiles.Any())
        //        {
        //            return Json(new { success = false, message = "No dubber files found" });
        //        }

        //        // Start processing
        //        var jobId = Guid.NewGuid().ToString();
        //        var modelPath = GetModelPath();

        //        var status = new ProcessingStatus
        //        {
        //            JobId = jobId,
        //            Status = "processing",
        //            Progress = 0,
        //            StartTime = DateTime.Now,
        //            TotalDubbers = dubberFiles.Count
        //        };

        //        _processingJobs[jobId] = status;

        //        Task.Run(() => ProcessVoiceAnalysisOptimized(jobId, originalPath, dubberFiles, modelPath));

        //        return Json(new { success = true, jobId = jobId });
        //    }
        //    catch (Exception ex)
        //    {
        //        return Json(new { success = false, message = ex.Message });
        //    }
        //}

        /// <summary>
        /// Process voice similarity analysis (runs in background)
        /// </summary>
        private void ProcessAnalysis(string jobId)
        {
            try
            {
                if (!_analysisJobs.ContainsKey(jobId))
                    return;

                var job = _analysisJobs[jobId];
                var results = new List<SimilarityResult>();
                var dubbersList = job.DubberFiles.ToList();

                System.Diagnostics.Debug.WriteLine("Using Accord.NET for voice analysis");

                using (var analyzer = new Infrastructure.AccordVoiceAnalyzer())
                {
                    // Extract features from original voice
                    System.Diagnostics.Debug.WriteLine("Extracting features from original...");
                    var originalFeatures = analyzer.ExtractFeatures(job.OriginalFilePath);

                    job.Progress = 10;
                    job.CurrentDubber = "Processing...";

                    // Process each dubber file
                    for (int i = 0; i < dubbersList.Count; i++)
                    {
                        var dubber = dubbersList[i];
                        var dubberName = dubber.Key;
                        var dubberFilePath = dubber.Value;

                        try
                        {
                            // Update progress
                            job.CurrentDubber = dubberName;
                            job.Progress = 10 + (int)((i / (double)dubbersList.Count) * 90);

                            System.Diagnostics.Debug.WriteLine($"Processing: {dubberName}");

                            // Extract dubber features
                            var dubberFeatures = analyzer.ExtractFeatures(dubberFilePath);

                            // Calculate similarity
                            double similarity = analyzer.CalculateSimilarity(originalFeatures, dubberFeatures);

                            // Create result with all similarity metrics
                            var result = new SimilarityResult
                            {
                                DubberName = dubberName,
                                OverallSimilarity = Math.Round(similarity, 2),
                                PitchSimilarity = Math.Round(similarity, 2),
                                TimbreSimilarity = Math.Round(similarity, 2),
                                TonalitySimilarity = Math.Round(similarity, 2),
                                EnergySimilarity = Math.Round(similarity, 2),
                                RhythmSimilarity = Math.Round(similarity, 2)
                            };

                            results.Add(result);

                            System.Diagnostics.Debug.WriteLine($"{dubberName}: {similarity:F2}%");
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error processing {dubberName}: {ex.Message}");
                            // Continue processing other dubbers even if one fails
                        }
                    }

                    // Sort results by overall similarity (descending)
                    results = results.OrderByDescending(r => r.OverallSimilarity).ToList();

                    // Update job with results
                    job.Status = "completed";
                    job.Progress = 100;
                    job.Results = results;
                    job.EndTime = DateTime.Now;
                    job.CurrentDubber = "Completed";

                    System.Diagnostics.Debug.WriteLine($"Analysis complete. Top match: {results.FirstOrDefault()?.DubberName} ({results.FirstOrDefault()?.OverallSimilarity:F2}%)");
                }
            }
            catch (Exception ex)
            {
                if (_analysisJobs.ContainsKey(jobId))
                {
                    _analysisJobs[jobId].Status = "error";
                    _analysisJobs[jobId].Error = ex.Message;
                }

                System.Diagnostics.Debug.WriteLine($"Error in voice analysis: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }

        /// <summary>
        /// Analyze voice similarity between original and dubber file
        /// TODO: Replace with actual voice analysis algorithm
        /// </summary>
        private SimilarityResult AnalyzeVoiceSimilarity(string originalFile, string dubberFile)
        {
            // This is a placeholder implementation
            // Replace with actual voice similarity analysis using your audio processing library
            // Example: Use NAudio to extract audio features, then compare them

            var random = new Random(Guid.NewGuid().GetHashCode());

            var pitch = 70 + random.NextDouble() * 30;
            var timbre = 70 + random.NextDouble() * 30;
            var tonality = 70 + random.NextDouble() * 30;
            var energy = 70 + random.NextDouble() * 30;
            var rhythm = 70 + random.NextDouble() * 30;

            var overall = (pitch + timbre + tonality + energy + rhythm) / 5.0;

            return new SimilarityResult
            {
                PitchSimilarity = pitch,
                TimbreSimilarity = timbre,
                TonalitySimilarity = tonality,
                EnergySimilarity = energy,
                RhythmSimilarity = rhythm,
                OverallSimilarity = overall
            };
        }

        /// <summary>
        /// Get analysis job status
        /// </summary>
        [HttpGet]
        public JsonResult GetStatus(string jobId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(jobId))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Job ID is required"
                    }, JsonRequestBehavior.AllowGet);
                }

                if (!_analysisJobs.ContainsKey(jobId))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Job not found"
                    }, JsonRequestBehavior.AllowGet);
                }

                var job = _analysisJobs[jobId];

                // Calculate processing time if job is completed
                string processingTime = null;
                if (job.Status == "completed" && job.StartTime.HasValue && job.EndTime.HasValue)
                {
                    var duration = job.EndTime.Value - job.StartTime.Value;
                    processingTime = duration.TotalSeconds < 60
                        ? $"{duration.TotalSeconds:F1}s"
                        : $"{duration.TotalMinutes:F1}m";
                }

                return Json(new
                {
                    success = true,
                    status = job.Status,
                    progress = job.Progress,
                    currentDubber = job.CurrentDubber,
                    results = job.Results,
                    error = job.Error,
                    processingTime = processingTime  // ✅ Added
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error getting status: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }

        /// <summary>
        /// Download results as CSV
        /// </summary>
        [HttpGet]
        public ActionResult DownloadResults(string jobId)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(jobId) || !_analysisJobs.ContainsKey(jobId))
                {
                    return Content("Job not found");
                }

                var job = _analysisJobs[jobId];
                if (job.Results == null || job.Results.Count == 0)
                {
                    return Content("No results available");
                }

                // Create CSV content
                var csv = new System.Text.StringBuilder();
                csv.AppendLine("Rank,Dubber Name,Overall Similarity,Pitch,Timbre,Tonality,Energy,Rhythm");

                for (int i = 0; i < job.Results.Count; i++)
                {
                    var result = job.Results[i];
                    csv.AppendLine(string.Format("{0},{1},{2:F2},{3:F2},{4:F2},{5:F2},{6:F2},{7:F2}",
                        i + 1,
                        result.DubberName,
                        result.OverallSimilarity,
                        result.PitchSimilarity,
                        result.TimbreSimilarity,
                        result.TonalitySimilarity,
                        result.EnergySimilarity,
                        result.RhythmSimilarity));
                }

                var fileName = string.Format("voice_similarity_results_{0}.csv",
                    DateTime.Now.ToString("yyyyMMdd_HHmmss"));

                return File(System.Text.Encoding.UTF8.GetBytes(csv.ToString()),
                    "text/csv",
                    fileName);
            }
            catch (Exception ex)
            {
                return Content("Error generating CSV: " + ex.Message);
            }
        }
    

        // POST: Start analysis process - OPTIMIZED VERSION

        /// <summary>
        /// Validate if a file exists and is an audio file
        /// </summary>
        /// 

        [HttpGet]
        public JsonResult ValidateFile(string filePath)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(filePath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "File path is required"
                    }, JsonRequestBehavior.AllowGet);
                }

                if (!System.IO.File.Exists(filePath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "File does not exist"
                    }, JsonRequestBehavior.AllowGet);
                }

                var extension = Path.GetExtension(filePath).ToLower();
                if (!_audioExtensions.Contains(extension))
                {
                    return Json(new
                    {
                        success = false,
                        message = "File is not a supported audio format"
                    }, JsonRequestBehavior.AllowGet);
                }

                return Json(new
                {
                    success = true,
                    fileName = Path.GetFileName(filePath),
                    message = "File validated successfully"
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = "Error validating file: " + ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet]
        public ActionResult DiagnoseAssembly()
        {
            try
            {
                var results = new List<object>();

                // Get all loaded assemblies with "Onnx" in the name
                var assemblies = AppDomain.CurrentDomain.GetAssemblies()
                    .Where(a => a.FullName.ToUpper().Contains("ONNX"))
                    .ToList();

                foreach (var asm in assemblies)
                {
                    results.Add(new
                    {
                        fullName = asm.FullName,
                        location = asm.Location,
                        isDynamic = asm.IsDynamic,
                        isManaged = asm.Location.ToUpper().Contains("MANAGED"),
                        fileExists = !string.IsNullOrEmpty(asm.Location) && System.IO.File.Exists(asm.Location),
                        fileSize = !string.IsNullOrEmpty(asm.Location) && System.IO.File.Exists(asm.Location)
                            ? new System.IO.FileInfo(asm.Location).Length / 1024 + " KB"
                            : "N/A"
                    });
                }

                // Also check what's in bin folder
                var binPath = Server.MapPath("~/bin");
                var binFiles = System.IO.Directory.GetFiles(binPath, "*Onnx*.dll", System.IO.SearchOption.TopDirectoryOnly)
                    .Select(f => new
                    {
                        fileName = System.IO.Path.GetFileName(f),
                        fullPath = f,
                        size = new System.IO.FileInfo(f).Length / 1024 + " KB",
                        lastModified = System.IO.File.GetLastWriteTime(f)
                    });

                return Json(new
                {
                    success = true,
                    loadedAssemblies = results,
                    binFolder = binPath,
                    filesInBin = binFiles
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    error = ex.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet]
        public ActionResult TestClean()
        {
            try
            {
                // Check assembly version
                var onnxAssembly = typeof(InferenceSession).Assembly;
                var version = onnxAssembly.GetName().Version;
                var location = onnxAssembly.Location;

                return Json(new
                {
                    success = true,
                    assemblyVersion = version.ToString(),
                    assemblyLocation = location,
                    isManaged = location.Contains("Managed")
                }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    error = ex.Message,
                    innerError = ex.InnerException?.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }
        [HttpGet]
        public ActionResult TestManagedVersion()
        {
            try
            {
                var modelPath = GetModelPath();

                // Check if model exists
                if (!System.IO.File.Exists(modelPath))
                {
                    return Json(new
                    {
                        success = false,
                        message = "Model not found. Please download it first.",
                        expectedPath = modelPath,
                        downloadUrl = Url.Action("DownloadSpeakerModel")
                    }, JsonRequestBehavior.AllowGet);
                }

                // Try to create analyzer
                var sw = System.Diagnostics.Stopwatch.StartNew();

                using (var analyzer = new Infrastructure.AIVoiceSimilarityAnalyzer(modelPath))
                {
                    sw.Stop();

                    return Json(new
                    {
                        success = true,
                        message = "✓ ONNX Runtime Managed is working perfectly!",
                        version = "Managed 1.14.1",
                        loadTimeMs = sw.ElapsedMilliseconds,
                        modelPath = modelPath
                    }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    message = ex.Message,
                    type = ex.GetType().Name,
                    innerException = ex.InnerException?.Message
                }, JsonRequestBehavior.AllowGet);
            }
        }
        // Optimized background processing method

        // Background processing method using Accord.NET
        private void ProcessVoiceAnalysisOptimized(
            string jobId,
            string originalPath,
            Dictionary<string, string> dubberFiles,
            string modelPath) // modelPath not used with Accord
        {
            try
            {
                var status = _processingJobs[jobId];
                status.TotalDubbers = dubberFiles.Count;
                status.CurrentDubber = "Starting...";

                System.Diagnostics.Debug.WriteLine("Using Accord.NET for voice analysis");

                using (var analyzer = new Infrastructure.AccordVoiceAnalyzer())
                {
                    // Extract original voice features
                    System.Diagnostics.Debug.WriteLine("Extracting features from original...");
                    var originalFeatures = analyzer.ExtractFeatures(originalPath);
                    status.Progress = 10;

                    var results = new List<Infrastructure.VoiceSimilarityResult>();
                    int processed = 0;

                    // Process each dubber
                    foreach (var dubber in dubberFiles)
                    {
                        try
                        {
                            status.CurrentDubber = dubber.Key;
                            status.Progress = 10 + (int)((processed / (double)dubberFiles.Count) * 90);

                            System.Diagnostics.Debug.WriteLine($"Processing: {dubber.Key}");

                            // Extract dubber features
                            var dubberFeatures = analyzer.ExtractFeatures(dubber.Value);

                            // Calculate similarity
                            double similarity = analyzer.CalculateSimilarity(originalFeatures, dubberFeatures);

                            results.Add(new Infrastructure.VoiceSimilarityResult
                            {
                                DubberName = dubber.Key,
                                OverallSimilarity = Math.Round(similarity, 2),
                                PitchSimilarity = Math.Round(similarity, 2),
                                TimbreSimilarity = Math.Round(similarity, 2),
                                TonalitySimilarity = Math.Round(similarity, 2),
                                EnergySimilarity = Math.Round(similarity, 2),
                                RhythmSimilarity = Math.Round(similarity, 2)
                            });

                            System.Diagnostics.Debug.WriteLine($"{dubber.Key}: {similarity:F2}%");

                            processed++;
                        }
                        catch (Exception ex)
                        {
                            System.Diagnostics.Debug.WriteLine($"Error processing {dubber.Key}: {ex.Message}");
                        }
                    }

                    // Sort and complete
                    status.Results = results.OrderByDescending(r => r.OverallSimilarity).ToList();
                    status.Status = "completed";
                    status.Progress = 100;
                    status.EndTime = DateTime.Now;
                    status.CurrentDubber = "Completed";

                    System.Diagnostics.Debug.WriteLine($"Analysis complete. Top match: {status.Results.FirstOrDefault()?.DubberName} ({status.Results.FirstOrDefault()?.OverallSimilarity:F2}%)");
                }
            }
            catch (Exception ex)
            {
                var status = _processingJobs[jobId];
                status.Status = "error";
                status.Error = ex.Message;
                System.Diagnostics.Debug.WriteLine($"Error in voice analysis: {ex.Message}");
                System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }

        [HttpGet]
        public ActionResult TestAccordAnalyzer()
        {
            try
            {
                System.Diagnostics.Debug.WriteLine("Testing Accord.NET analyzer...");

                using (var analyzer = new Infrastructure.AccordVoiceAnalyzer())
                {
                    return Json(new
                    {
                        success = true,
                        message = "Accord.NET voice analyzer initialized successfully!",
                        method = "100% C# managed - no native dependencies"
                    }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new
                {
                    success = false,
                    error = ex.Message,
                    stackTrace = ex.StackTrace
                }, JsonRequestBehavior.AllowGet);
            }
        }
 
        //private void ProcessVoiceAnalysisOptimized(
        //    string jobId,
        //    string originalPath,
        //    Dictionary<string, string> dubberFiles,
        //    string modelPath)
        //{
        //    try
        //    {
        //        var status = _processingJobs[jobId];

        //        using (var analyzer = new Infrastructure.AIVoiceSimilarityAnalyzer(modelPath))
        //        {
        //            status.TotalDubbers = dubberFiles.Count;

        //            // Process each dubber with progress updates
        //            int processed = 0;
        //            var partialResults = new List<Infrastructure.VoiceSimilarityResult>();

        //            // Extract original embedding first
        //            System.Diagnostics.Debug.WriteLine("Extracting original voice embedding...");
        //            var originalEmbedding = analyzer.ExtractVoiceEmbedding(originalPath);

        //            foreach (var dubber in dubberFiles)
        //            {
        //                try
        //                {
        //                    status.CurrentDubber = dubber.Key;
        //                    status.Progress = (int)((processed / (double)dubberFiles.Count) * 90);

        //                    System.Diagnostics.Debug.WriteLine($"Processing: {dubber.Key}");

        //                    // Extract dubber embedding
        //                    var dubberEmbedding = analyzer.ExtractVoiceEmbedding(dubber.Value);

        //                    // Calculate similarity
        //                    double similarity = CalculateCosineSimilarity(originalEmbedding, dubberEmbedding);

        //                    partialResults.Add(new Infrastructure.VoiceSimilarityResult
        //                    {
        //                        DubberName = dubber.Key,
        //                        OverallSimilarity = Math.Round(similarity * 100, 2),
        //                        PitchSimilarity = Math.Round(similarity * 100, 2),
        //                        TimbreSimilarity = Math.Round(similarity * 100, 2),
        //                        TonalitySimilarity = Math.Round(similarity * 100, 2),
        //                        EnergySimilarity = Math.Round(similarity * 100, 2),
        //                        RhythmSimilarity = Math.Round(similarity * 100, 2)
        //                    });

        //                    processed++;
        //                }
        //                catch (Exception ex)
        //                {
        //                    System.Diagnostics.Debug.WriteLine($"Error processing {dubber.Key}: {ex.Message}");
        //                    // Continue with other dubbers
        //                }
        //            }

        //            // Sort results by similarity
        //            var sortedResults = partialResults.OrderByDescending(r => r.OverallSimilarity).ToList();

        //            // Update status with results
        //            status.Status = "completed";
        //            status.Progress = 100;
        //            status.Results = sortedResults;
        //            status.EndTime = DateTime.Now;
        //            status.CurrentDubber = "Completed";
        //        }
        //    }
        //    catch (Exception ex)
        //    {
        //        var status = _processingJobs[jobId];
        //        status.Status = "error";
        //        status.Error = ex.Message;
        //        System.Diagnostics.Debug.WriteLine($"Error in voice analysis: {ex.Message}");
        //        System.Diagnostics.Debug.WriteLine($"Stack trace: {ex.StackTrace}");
        //    }
        //}
        // GET: Check processing status
        //[HttpGet]
        //public JsonResult GetStatus(string jobId)
        //{
        //    if (_processingJobs.TryGetValue(jobId, out var status))
        //    {
        //        return Json(new
        //        {
        //            success = true,
        //            status = status.Status,
        //            progress = status.Progress,
        //            currentDubber = status.CurrentDubber,
        //            totalDubbers = status.TotalDubbers,
        //            results = status.Results,
        //            error = status.Error
        //        }, JsonRequestBehavior.AllowGet);
        //    }

        //    return Json(new { success = false, message = "Job not found" }, JsonRequestBehavior.AllowGet);
        //}

        // Background processing method
        private void ProcessVoiceAnalysis(string jobId, string originalPath, string dubbersFolder, string modelPath)
        {
            try
            {
                var status = _processingJobs[jobId];

                using (var analyzer = new Infrastructure.AIVoiceSimilarityAnalyzer(modelPath))
                {
                    // Get all dubber files
                    var dubberFiles = Directory.GetFiles(dubbersFolder);
                    var dubbers = new Dictionary<string, string>();

                    foreach (var file in dubberFiles)
                    {
                        // Extract dubber name from filename (without extension)
                        var dubberName = Path.GetFileNameWithoutExtension(file);
                        dubbers[dubberName] = file;
                    }

                    status.TotalDubbers = dubbers.Count;

                    // Process each dubber with progress updates
                    int processed = 0;
                    var partialResults = new List<Infrastructure.VoiceSimilarityResult>();

                    // Extract original embedding first
                    Console.WriteLine("Extracting original voice embedding...");
                    var originalEmbedding = analyzer.ExtractVoiceEmbedding(originalPath);

                    foreach (var dubber in dubbers)
                    {
                        try
                        {
                            status.CurrentDubber = dubber.Key;
                            status.Progress = (int)((processed / (double)dubbers.Count) * 90); // Reserve 10% for final processing

                            Console.WriteLine($"Processing: {dubber.Key}");

                            // Extract dubber embedding
                            var dubberEmbedding = analyzer.ExtractVoiceEmbedding(dubber.Value);

                            // Calculate similarity
                            double similarity = CalculateCosineSimilarity(originalEmbedding, dubberEmbedding);

                            partialResults.Add(new Infrastructure.VoiceSimilarityResult
                            {
                                DubberName = dubber.Key,
                                OverallSimilarity = Math.Round(similarity * 100, 2),
                                PitchSimilarity = Math.Round(similarity * 100, 2),
                                TimbreSimilarity = Math.Round(similarity * 100, 2),
                                TonalitySimilarity = Math.Round(similarity * 100, 2),
                                EnergySimilarity = Math.Round(similarity * 100, 2),
                                RhythmSimilarity = Math.Round(similarity * 100, 2)
                            });

                            processed++;
                        }
                        catch (Exception ex)
                        {
                            Console.WriteLine($"Error processing {dubber.Key}: {ex.Message}");
                            // Continue with other dubbers
                        }
                    }

                    // Sort results by similarity
                    var sortedResults = partialResults.OrderByDescending(r => r.OverallSimilarity).ToList();

                    // Update status with results
                    status.Status = "completed";
                    status.Progress = 100;
                    status.Results = sortedResults;
                    status.EndTime = DateTime.Now;
                    status.CurrentDubber = "Completed";
                }
            }
            catch (Exception ex)
            {
                var status = _processingJobs[jobId];
                status.Status = "error";
                status.Error = ex.Message;
                Console.WriteLine($"Error in voice analysis: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }

        // Helper method for cosine similarity (extracted from analyzer)
        private double CalculateCosineSimilarity(float[] embedding1, float[] embedding2)
        {
            if (embedding1.Length != embedding2.Length)
                return 0;

            double dotProduct = 0;

            for (int i = 0; i < embedding1.Length; i++)
            {
                dotProduct += embedding1[i] * embedding2[i];
            }

            // Since embeddings are normalized, dot product = cosine similarity
            return Math.Max(0, Math.Min(1, dotProduct));
        }

        // GET: Download results as CSV
        //[HttpGet]
        //public ActionResult DownloadResults(string jobId)
        //{
        //    if (!_processingJobs.TryGetValue(jobId, out var status) || status.Results == null)
        //    {
        //        return HttpNotFound();
        //    }

        //    var csv = new System.Text.StringBuilder();
        //    csv.AppendLine("Rank,Dubber Name,Overall Similarity %,Pitch %,Timbre %,Tonality %,Energy %,Rhythm %");

        //    int rank = 1;
        //    foreach (var result in status.Results)
        //    {
        //        csv.AppendLine($"{rank},{result.DubberName},{result.OverallSimilarity:F2}," +
        //                      $"{result.PitchSimilarity:F2},{result.TimbreSimilarity:F2}," +
        //                      $"{result.TonalitySimilarity:F2},{result.EnergySimilarity:F2}," +
        //                      $"{result.RhythmSimilarity:F2}");
        //        rank++;
        //    }

        //    var bytes = System.Text.Encoding.UTF8.GetBytes(csv.ToString());
        //    return File(bytes, "text/csv", $"voice_analysis_results_{DateTime.Now:yyyyMMddHHmmss}.csv");
        //}

        // GET: Clean old jobs (call this periodically or on app start)
        public ActionResult CleanOldJobs()
        {
            try
            {
                var cutoffTime = DateTime.Now.AddHours(-24);
                var oldJobs = _processingJobs.Where(j => j.Value.StartTime < cutoffTime).ToList();

                foreach (var job in oldJobs)
                {
                    _processingJobs.TryRemove(job.Key, out _);
                }

                return Json(new { success = true, cleaned = oldJobs.Count }, JsonRequestBehavior.AllowGet);
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }

        public async Task<ActionResult> DownloadSpeakerModel()
        {
            var modelPath = Server.MapPath("~/App_Data/Models");
            Directory.CreateDirectory(modelPath);

            var modelFile = Path.Combine(modelPath, "speaker_verification.onnx");

            if (System.IO.File.Exists(modelFile))
            {
                return Json(new { success = true, message = "Model already downloaded", size = "7MB" }, JsonRequestBehavior.AllowGet);
            }

            try
            {
                using (var client = new System.Net.Http.HttpClient())
                {
                    // Modello universale - funziona con TUTTE le lingue
                    var url = "https://github.com/k2-fsa/sherpa-onnx/releases/download/speaker-recongition-models/wespeaker_en_voxceleb_CAM++.onnx";

                    var data = await client.GetByteArrayAsync(url);
                    System.IO.File.WriteAllBytes(modelFile, data);

                    return Json(new
                    {
                        success = true,
                        message = "Model downloaded! Works with any language (Italian, English, etc.)",
                        size = $"{data.Length / 1024 / 1024}MB"
                    }, JsonRequestBehavior.AllowGet);
                }
            }
            catch (Exception ex)
            {
                return Json(new { success = false, message = ex.Message }, JsonRequestBehavior.AllowGet);
            }
        }
    }
    // Model for StartAnalysis request
    public class StartAnalysisRequest
    {
        public string OriginalFileName { get; set; }
        public List<string> DubberFileNames { get; set; }
    }
    // Processing status model
    public class ProcessingStatus
    {
        public string JobId { get; set; }
        public string Status { get; set; } // processing, completed, error
        public int Progress { get; set; }
        public string CurrentDubber { get; set; }
        public int TotalDubbers { get; set; }
        public DateTime StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public List<Infrastructure.VoiceSimilarityResult> Results { get; set; }
        public string Error { get; set; }
    }
    #region Models

    /// <summary>
    /// Analysis request model
    /// </summary>
    public class AnalysisRequest
    {
        public string OriginalFilePath { get; set; }
        public string DubbersFolderPath { get; set; }
        public List<string> selectedDubberFiles { get; set; }
    }

    /// <summary>
    /// Analysis job model
    /// </summary>
    public class AnalysisJob
    {
        public string JobId { get; set; }
        public string OriginalFilePath { get; set; }
        public Dictionary<string, string> DubberFiles { get; set; } // Name -> Full path
        public string Status { get; set; } // "processing", "completed", "error"
        public int Progress { get; set; }
        public string CurrentDubber { get; set; }
        public List<SimilarityResult> Results { get; set; }
        public string Error { get; set; }
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
    }

    /// <summary>
    /// Similarity result model
    /// </summary>
    public class SimilarityResult
    {
        public string DubberName { get; set; }
        public double OverallSimilarity { get; set; }
        public double PitchSimilarity { get; set; }
        public double TimbreSimilarity { get; set; }
        public double TonalitySimilarity { get; set; }
        public double EnergySimilarity { get; set; }
        public double RhythmSimilarity { get; set; }
    }
    /// <summary>
    /// Limited stream for range requests
    /// </summary>
    
    #endregion
}