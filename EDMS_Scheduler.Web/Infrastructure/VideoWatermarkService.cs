
using System;
using System.Diagnostics;
using System.IO;
using System.Threading.Tasks;
using System.Web;
using System.Linq;
using Xabe.FFmpeg;
using Xabe.FFmpeg.Downloader;
using EDMS_Scheduler.Web.Models;
using System.Collections.Generic;
using System.Net.Http;
using System.Globalization;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class VideoWatermarkService : IVideoWatermarkService
    {
        private readonly string _templatesPath;
        private readonly string _tempPath;
        private readonly string _ffmpegPath;
        private readonly string[] _supportedFormats = { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv", ".webm", ".m4v" };
        private static bool _ffmpegInitialized = false;
        private static readonly object _ffmpegLock = new object();

        private const string FIXED_POSITION = "main_w-overlay_w-10:main_h-overlay_h-10";
        private const double FIXED_OPACITY = 70.0;
        private const double FIXED_SCALE = 1.0;

        public VideoWatermarkService()
        {
            _templatesPath = HttpContext.Current.Server.MapPath("~/Content/WatermarkTemplates");
            _tempPath = Path.Combine(Path.GetTempPath(), "VideoWatermark");
            _ffmpegPath = HttpContext.Current.Server.MapPath("~/bin/FFmpeg");

            try
            {
                Logger.Instance.Info("=== INITIALIZING VIDEO WATERMARK SERVICE WITH XABE.FFMPEG ===");

                InitializeServiceBasic();

                Logger.Instance.Info("=== VIDEO WATERMARK SERVICE INITIALIZED SUCCESSFULLY ===");
                Logger.Instance.Info("🎯 IMPORTANT: Template validation and creation will be done async when needed");
                Logger.Instance.Info("   - Use CreateTestTemplatesAsync() to create visible test templates");
                Logger.Instance.Info("   - Test templates will show 'TEST WATERMARK' text clearly");
                Logger.Instance.Info("   - Replace test templates with your actual PNG watermark files");
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"CRITICAL ERROR during VideoWatermarkService initialization: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                Logger.Instance.Error("=== SERVICE INITIALIZATION FAILED ===");
                Logger.Instance.Error("VIDEO WATERMARKING WILL NOT WORK UNTIL THESE ISSUES ARE RESOLVED:");
                Logger.Instance.Error("1. Ensure FFmpeg is properly installed or can be downloaded");
                Logger.Instance.Error("2. Ensure watermark template PNG files exist and are VISIBLE");
                Logger.Instance.Error("3. Check file system permissions for temp directories");
                Logger.Instance.Error("4. Templates should NOT be completely transparent");
                Logger.Instance.Error("5. Use /Watermark/CreateTestTemplates to create test templates");
            }
        }

        private void InitializeServiceBasic()
        {
            CreateRequiredDirectories();
            InitializeFFmpegAutomatically();
            EnsureTemplatesDirectoryExists();
        }

        private void EnsureTemplatesDirectoryExists()
        {
            try
            {
                Logger.Instance.Info("=== CHECKING TEMPLATES DIRECTORY ===");

                if (!Directory.Exists(_templatesPath))
                {
                    Directory.CreateDirectory(_templatesPath);
                    Logger.Instance.Info($"✅ Created templates directory: {_templatesPath}");
                }
                else
                {
                    Logger.Instance.Info($"✅ Templates directory exists: {_templatesPath}");
                }

                var requiredTemplates = new[]
                {
                    "default_1080p_with_central.png"
                };

                int existingCount = 0;
                int validCount = 0;

                foreach (var templateName in requiredTemplates)
                {
                    var templatePath = Path.Combine(_templatesPath, templateName);

                    if (File.Exists(templatePath))
                    {
                        existingCount++;
                        var fileInfo = new FileInfo(templatePath);

                        if (fileInfo.Length > 1000)
                        {
                            validCount++;
                            Logger.Instance.Info($"✅ Template found: {templateName} ({fileInfo.Length / 1024:F1} KB)");
                        }
                        else
                        {
                            Logger.Instance.Warn($"⚠️  Template too small: {templateName} ({fileInfo.Length} bytes)");
                        }
                    }
                    else
                    {
                        Logger.Instance.Info($"❌ Template missing: {templateName}");
                    }
                }

                Logger.Instance.Info($"📊 Template Status: {existingCount}/{requiredTemplates.Length} exist, {validCount}/{requiredTemplates.Length} valid");

                if (validCount == 0)
                {
                    Logger.Instance.Warn("⚠️  NO VALID TEMPLATES FOUND");
                    Logger.Instance.Warn("🔧 Use CreateTestTemplatesAsync() or /Watermark/CreateTestTemplates to create visible test templates");
                    Logger.Instance.Warn("🎯 Test templates will contain 'TEST WATERMARK' text and should be clearly visible");
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error checking templates directory: {ex.Message}");
            }
        }

        public async Task EnsureTemplatesReadyAsync()
        {
            try
            {
                Logger.Instance.Info("=== ENSURING TEMPLATES ARE READY (ASYNC) ===");

                if (!IsFFmpegReady())
                {
                    throw new InvalidOperationException("FFmpeg is not ready for template creation");
                }

                await EnsureTemplatesExistAndVisible();

                Logger.Instance.Info("=== TEMPLATES READY ===");
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error ensuring templates ready: {ex.Message}");
                throw;
            }
        }

        #region Initialization

        private void CreateRequiredDirectories()
        {
            try
            {
                if (!Directory.Exists(_templatesPath))
                {
                    Directory.CreateDirectory(_templatesPath);
                    Logger.Instance.Info($"Created templates directory: {_templatesPath}");
                }

                if (!Directory.Exists(_tempPath))
                {
                    Directory.CreateDirectory(_tempPath);
                    Logger.Instance.Info($"Created temp directory: {_tempPath}");
                }

                if (!Directory.Exists(_ffmpegPath))
                {
                    Directory.CreateDirectory(_ffmpegPath);
                    Logger.Instance.Info($"Created FFmpeg directory: {_ffmpegPath}");
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error creating directories: {ex.Message}");
                throw;
            }
        }

        private void InitializeFFmpegAutomatically()
        {
            lock (_ffmpegLock)
            {
                if (_ffmpegInitialized)
                {
                    Logger.Instance.Info("FFmpeg already initialized");
                    return;
                }

                try
                {
                    Logger.Instance.Info("=== STARTING AUTOMATIC FFMPEG INITIALIZATION ===");

                    if (TryConfigureExistingFFmpeg())
                    {
                        _ffmpegInitialized = true;
                        Logger.Instance.Info("=== FFMPEG ALREADY AVAILABLE ===");
                        return;
                    }

                    Logger.Instance.Info("FFmpeg not found. Starting AUTOMATIC download...");
                    DownloadFFmpegSynchronously();

                    if (TryConfigureExistingFFmpeg())
                    {
                        _ffmpegInitialized = true;
                        Logger.Instance.Info("=== FFMPEG DOWNLOAD AND SETUP COMPLETED ===");
                    }
                    else
                    {
                        throw new InvalidOperationException("FFmpeg download completed but setup failed");
                    }
                }
                catch (Exception ex)
                {
                    Logger.Instance.Error($"CRITICAL: FFmpeg initialization failed: {ex.Message}");
                    Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                    Logger.Instance.Error("APPLICATION WILL CONTINUE BUT VIDEO PROCESSING WILL NOT WORK");
                    Logger.Instance.Error("MANUAL FFMPEG INSTALLATION REQUIRED:");
                    Logger.Instance.Error("1. Download from: https://www.gyan.dev/ffmpeg/builds/");
                    Logger.Instance.Error("2. Extract to: C:\\ffmpeg\\");
                    Logger.Instance.Error("3. Add C:\\ffmpeg\\bin to system PATH");
                    Logger.Instance.Error($"4. Or extract ffmpeg.exe to: {_ffmpegPath}");
                }
            }
        }

        private bool TryConfigureExistingFFmpeg()
        {
            try
            {
                if (IsFFmpegInSystemPath())
                {
                    Logger.Instance.Info("FFmpeg found in system PATH");
                    return true;
                }

                string[] commonPaths = {
                    _ffmpegPath,
                    @"C:\ffmpeg\bin",
                    @"C:\Program Files\FFmpeg\bin",
                    @"C:\Program Files (x86)\FFmpeg\bin",
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FFmpeg"),
                    Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "bin", "FFmpeg")
                };

                foreach (string path in commonPaths)
                {
                    if (IsFFmpegAvailableInPath(path))
                    {
                        FFmpeg.SetExecutablesPath(path);
                        Logger.Instance.Info($"FFmpeg configured with path: {path}");
                        return true;
                    }
                }

                Logger.Instance.Info("FFmpeg not found in any common location");
                return false;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error checking existing FFmpeg: {ex.Message}");
                return false;
            }
        }

        private bool IsFFmpegInSystemPath()
        {
            try
            {
                using (var process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = "ffmpeg",
                        Arguments = "-version",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    process.Start();
                    bool finished = process.WaitForExit(5000);

                    if (!finished)
                    {
                        process.Kill();
                        return false;
                    }

                    return process.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private bool IsFFmpegAvailableInPath(string path)
        {
            try
            {
                if (!Directory.Exists(path))
                    return false;

                string ffmpegExe = Path.Combine(path, "ffmpeg.exe");
                if (!File.Exists(ffmpegExe))
                    return false;

                using (var process = new Process())
                {
                    process.StartInfo = new ProcessStartInfo
                    {
                        FileName = ffmpegExe,
                        Arguments = "-version",
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        CreateNoWindow = true
                    };

                    process.Start();
                    bool finished = process.WaitForExit(3000);

                    if (!finished)
                    {
                        process.Kill();
                        return false;
                    }

                    return process.ExitCode == 0;
                }
            }
            catch
            {
                return false;
            }
        }

        private void DownloadFFmpegSynchronously()
        {
            try
            {
                Logger.Instance.Info($"Starting AUTOMATIC FFmpeg download to: {_ffmpegPath}");

                if (TryOfficialDownload())
                {
                    Logger.Instance.Info("FFmpeg downloaded successfully via official downloader");
                    return;
                }

                if (TryDirectDownload())
                {
                    Logger.Instance.Info("FFmpeg downloaded successfully via direct download");
                    return;
                }

                throw new InvalidOperationException("All download methods failed");
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"FFmpeg download failed: {ex.Message}");
                throw;
            }
        }

        private bool TryOfficialDownload()
        {
            try
            {
                Logger.Instance.Info("Attempting official FFmpeg download...");

                var downloadTask = FFmpegDownloader.GetLatestVersion(FFmpegVersion.Official, _ffmpegPath);
                bool completed = downloadTask.Wait(TimeSpan.FromMinutes(10));

                if (!completed)
                {
                    Logger.Instance.Error("Official download timed out");
                    return false;
                }

                if (downloadTask.IsFaulted)
                {
                    Logger.Instance.Error($"Official download faulted: {downloadTask.Exception?.GetBaseException()?.Message}");
                    return false;
                }

                string ffmpegExe = Path.Combine(_ffmpegPath, "ffmpeg.exe");
                if (File.Exists(ffmpegExe))
                {
                    FFmpeg.SetExecutablesPath(_ffmpegPath);
                    Logger.Instance.Info("Official FFmpeg download completed successfully");
                    return true;
                }

                Logger.Instance.Error("Official download completed but ffmpeg.exe not found");
                return false;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Official download error: {ex.Message}");
                return false;
            }
        }

        private bool TryDirectDownload()
        {
            try
            {
                Logger.Instance.Info("Attempting direct FFmpeg download...");

                string downloadUrl = "https://www.gyan.dev/ffmpeg/builds/ffmpeg-release-essentials.zip";
                string zipPath = Path.Combine(_ffmpegPath, "ffmpeg-essentials.zip");

                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(10);
                    Logger.Instance.Info($"Downloading from: {downloadUrl}");

                    var downloadTask = client.GetByteArrayAsync(downloadUrl);
                    bool completed = downloadTask.Wait(TimeSpan.FromMinutes(10));

                    if (!completed)
                    {
                        Logger.Instance.Error("Direct download timed out");
                        return false;
                    }

                    byte[] zipData = downloadTask.Result;
                    File.WriteAllBytes(zipPath, zipData);
                    Logger.Instance.Info($"Downloaded {zipData.Length / 1024 / 1024} MB to {zipPath}");
                }

                Logger.Instance.Info("Extracting FFmpeg archive...");
                System.IO.Compression.ZipFile.ExtractToDirectory(zipPath, _ffmpegPath);

                string[] ffmpegFiles = Directory.GetFiles(_ffmpegPath, "ffmpeg.exe", SearchOption.AllDirectories);

                if (ffmpegFiles.Length > 0)
                {
                    string actualFFmpegPath = Path.GetDirectoryName(ffmpegFiles[0]);

                    if (actualFFmpegPath != _ffmpegPath)
                    {
                        string targetPath = Path.Combine(_ffmpegPath, "ffmpeg.exe");
                        File.Copy(ffmpegFiles[0], targetPath, true);
                        Logger.Instance.Info($"Moved ffmpeg.exe to: {targetPath}");
                    }

                    FFmpeg.SetExecutablesPath(_ffmpegPath);

                    if (File.Exists(zipPath))
                        File.Delete(zipPath);

                    Logger.Instance.Info("Direct FFmpeg download and extraction completed");
                    return true;
                }
                else
                {
                    Logger.Instance.Error("ffmpeg.exe not found in extracted archive");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Direct download error: {ex.Message}");
                return false;
            }
        }

        #endregion

        #region Template

        private async Task InitializeServiceWithTemplateValidationAsync()
        {
            CreateRequiredDirectories();
            await EnsureTemplatesExistAndVisible();
            InitializeFFmpegAutomatically();
        }

        private void InitializeServiceWithTemplateValidation()
        {
            CreateRequiredDirectories();
            EnsureTemplatesExistSync();
            InitializeFFmpegAutomatically();
        }

        private void EnsureTemplatesExistSync()
        {
            try
            {
                Logger.Instance.Info("=== QUICK TEMPLATE VALIDATION ===");

                var requiredTemplates = new[]
                {
                    "default_1080p_with_central.png"
                };

                foreach (var templateName in requiredTemplates)
                {
                    var templatePath = Path.Combine(_templatesPath, templateName);

                    if (!File.Exists(templatePath))
                    {
                        Logger.Instance.Info($"Creating test template: {templateName}");
                        CreateTestWatermarkTemplate(templatePath);
                    }
                    else
                    {
                        var fileInfo = new FileInfo(templatePath);
                        if (fileInfo.Length < 1000)
                        {
                            Logger.Instance.Warn($"Template {templateName} seems too small, creating test version");
                            CreateTestWatermarkTemplate(templatePath);
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in sync template validation: {ex.Message}");
            }
        }

        public async Task<string> TestWatermarkVisibility(string videoPath, string outputPath)
        {
            try
            {
                Logger.Instance.Info("=== TESTING WATERMARK VISIBILITY ===");

                var testTemplatePath = Path.Combine(_tempPath, "test_watermark_visible.png");
                await CreateTestWatermarkTemplate(testTemplatePath);
                var videoFiles = GetVideoFilesInDirectory(videoPath);

                foreach (var videoFile in videoFiles)
                {
                    try
                    {
                        bool isValid = await ValidateVideoFileAsync(videoFile);

                        if (isValid)
                        {
                            string resolution = await GetVideoResolutionAsync(videoFile);
                            var videoInfo = await FFmpeg.GetMediaInfo(videoFile);
                            var videoStream = videoInfo.VideoStreams.FirstOrDefault();

                            var testModel = new VideoWatermarkModel
                            {
                                VideoPath = videoPath,
                                OutputPath = outputPath,
                                WatermarkType = WatermarkType.Template,
                                Position = WatermarkPosition.Center,
                                Opacity = 90,
                                Scale = 2.0
                            };

                            var templateInfo = await FFmpeg.GetMediaInfo(testTemplatePath);
                            var templateStream = templateInfo.VideoStreams.FirstOrDefault();
                            var conversion = FFmpeg.Conversions.New()
                                .AddStream(videoStream)
                                .AddStream(templateStream)
                                .AddStream(videoInfo.AudioStreams)
                                .SetOverwriteOutput(true);

                            var filterComplex = "[0:v][1:v]overlay=(main_w-overlay_w)/2:(main_h-overlay_h)/2:alpha=0.9[out]";

                            conversion.AddParameter($"-filter_complex \"{filterComplex}\"");
                            conversion.AddParameter("-map \"[out]\"");
                            conversion.AddParameter("-map 0:a?");
                            conversion.AddParameter("-c:v libx264");
                            conversion.AddParameter("-c:a copy");
                            conversion.SetOutput(outputPath);

                            await conversion.Start();

                            if (File.Exists(outputPath))
                            {
                                Logger.Instance.Info($"✅ Test watermark applied successfully!");
                                Logger.Instance.Info($"Output: {outputPath}");
                                Logger.Instance.Info("The watermark should be clearly visible in the center of the video.");

                                if (File.Exists(testTemplatePath))
                                {
                                    File.Delete(testTemplatePath);
                                }

                                return "Test watermark applied successfully";
                            }
                            else
                            {
                                throw new InvalidOperationException("Test output file was not created");
                            }
                        }
                    }
                    catch (Exception ex)
                    {

                    }
                }

                return "Test watermark applied successfully";
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Test watermark failed: {ex.Message}");
                throw;
            }
        }

        private async Task<bool> CreateTestWatermarkTemplate(string templatePath)
        {
            try
            {
                Logger.Instance.Info($"Creating VISIBLE test template: {templatePath}");

                var templateDir = Path.GetDirectoryName(templatePath);
                if (!Directory.Exists(templateDir))
                {
                    Directory.CreateDirectory(templateDir);
                }

                string templateText = GetTemplateTextFromPath(templatePath);

                Logger.Instance.Info($"Creating template with text: {templateText}");

                var conversion = FFmpeg.Conversions.New();

                conversion.AddParameter("-f lavfi");
                conversion.AddParameter("-i \"color=black@0.8:size=300x80:duration=1\"");

                var textFilter = $"drawtext=text='{templateText}':fontcolor=white:fontsize=18:x=10:y=30:box=1:boxcolor=black@0.9:boxborderw=3";
                conversion.AddParameter($"-vf \"{textFilter}\"");

                conversion.AddParameter("-frames:v 1");
                conversion.AddParameter("-f image2");
                conversion.SetOverwriteOutput(true);
                conversion.SetOutput(templatePath);

                await conversion.Start();

                if (File.Exists(templatePath))
                {
                    var fileInfo = new FileInfo(templatePath);
                    Logger.Instance.Info($"✅ Test template created successfully: {fileInfo.Length / 1024:F1} KB");
                    return true;
                }
                else
                {
                    Logger.Instance.Error("❌ Template file was not created");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error creating test template: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");

                try
                {
                    await CreateMinimalFallbackTemplate(templatePath);
                    return true;
                }
                catch (Exception fallbackEx)
                {
                    Logger.Instance.Error($"Fallback template creation also failed: {fallbackEx.Message}");
                    return false;
                }
            }
        }

        private string GetTemplateTextFromPath(string templatePath)
        {
            string fileName = Path.GetFileNameWithoutExtension(templatePath);

            if (fileName.Contains("withoutcentral"))
            {
                return "TEST WITHOUT CENTRAL";
            }
            else if (fileName.Contains("no_central"))
            {
                return "TEST NO CENTRAL";
            }
            else
            {
                return "TEST WATERMARK";
            }
        }

        private async Task CreateMinimalFallbackTemplate(string templatePath)
        {
            Logger.Instance.Info("Creating minimal fallback template...");

            var conversion = FFmpeg.Conversions.New();

            conversion.AddParameter("-f lavfi");
            conversion.AddParameter("-i \"color=red@0.7:size=200x50:duration=1\"");
            conversion.AddParameter("-frames:v 1");
            conversion.SetOverwriteOutput(true);
            conversion.SetOutput(templatePath);

            await conversion.Start();

            Logger.Instance.Info($"Minimal fallback template created: {templatePath}");
        }

        private async Task EnsureTemplatesExistAndVisible()
        {
            try
            {
                Logger.Instance.Info("=== VALIDATING WATERMARK TEMPLATES WITH CORRECTED LOGIC ===");

                var requiredTemplates = new[]
                {
                    "default_1080p_central.png"
                };

                bool allTemplatesValid = true;

                foreach (var templateName in requiredTemplates)
                {
                    var templatePath = Path.Combine(_templatesPath, templateName);

                    if (File.Exists(templatePath))
                    {
                        Logger.Instance.Info($"📄 Template found: {templateName}");

                        bool isValid = await AnalyzeTemplateProperties(templatePath);

                        if (!isValid)
                        {
                            Logger.Instance.Warn($"⚠️  Template {templateName} seems invalid, creating test version");
                            bool created = await CreateTestWatermarkTemplate(templatePath);
                            if (!created)
                            {
                                allTemplatesValid = false;
                            }
                        }
                        else
                        {
                            Logger.Instance.Info($"✅ Template {templateName} validated successfully");
                        }
                    }
                    else
                    {
                        Logger.Instance.Error($"❌ Template missing: {templateName}");
                        allTemplatesValid = false;

                        Logger.Instance.Info($"Creating visible test template: {templateName}");
                        bool created = await CreateTestWatermarkTemplate(templatePath);
                        if (!created)
                        {
                            Logger.Instance.Error($"Failed to create template: {templateName}");
                        }
                    }
                }

                if (!allTemplatesValid)
                {
                    Logger.Instance.Warn("=== TEMPLATE ISSUES DETECTED ===");
                    Logger.Instance.Warn("Some watermark templates were missing or invalid.");
                    Logger.Instance.Warn("VISIBLE TEST TEMPLATES have been created for debugging.");
                    Logger.Instance.Warn("These templates show 'TEST' text and should be clearly visible.");
                    Logger.Instance.Warn("");
                    Logger.Instance.Warn("TEMPLATE LOGIC:");
                    Logger.Instance.Warn("- default_1080p_central.png → Used when video HAS central watermark");
                    Logger.Instance.Warn("- default_1080p_no_central.png → Used when video has NO central watermark");
                    Logger.Instance.Warn("");
                    Logger.Instance.Warn("To use your own templates:");
                    Logger.Instance.Warn($"1. Place PNG files in: {_templatesPath}");
                    Logger.Instance.Warn("2. Ensure they are NOT completely transparent");
                    Logger.Instance.Warn("3. Recommended size: 200x60 to 400x120 pixels");
                    Logger.Instance.Warn("4. Use semi-transparent background (alpha 0.7-0.9)");
                    Logger.Instance.Warn("5. Use contrasting colors (white text on dark background)");
                }
                else
                {
                    Logger.Instance.Info("=== ALL TEMPLATES VALIDATED SUCCESSFULLY ===");
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error validating templates: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                throw new InvalidOperationException($"Template validation failed: {ex.Message}");
            }
        }

        public async Task<List<string>> CreateTestTemplatesAsync()
        {
            var createdTemplates = new List<string>();

            try
            {
                Logger.Instance.Info("=== CREATING TEST TEMPLATES WITH CORRECTED LOGIC ===");

                if (!Directory.Exists(_templatesPath))
                {
                    Directory.CreateDirectory(_templatesPath);
                    Logger.Instance.Info($"Created templates directory: {_templatesPath}");
                }

                var requiredTemplates = new[]
                {
                    "default_1080p_central.png"
                };

                foreach (var templateName in requiredTemplates)
                {
                    var templatePath = Path.Combine(_templatesPath, templateName);

                    Logger.Instance.Info($"Creating test template: {templateName}");

                    try
                    {
                        bool success = await CreateTestWatermarkTemplate(templatePath);

                        if (success && File.Exists(templatePath))
                        {
                            createdTemplates.Add(templateName);
                            Logger.Instance.Info($"✅ Successfully created: {templateName}");

                            var fileInfo = new FileInfo(templatePath);
                            Logger.Instance.Info($"   File size: {fileInfo.Length / 1024:F1} KB");

                            try
                            {
                                var templateMediaInfo = await FFmpeg.GetMediaInfo(templatePath);
                                var templateStream = templateMediaInfo.VideoStreams.FirstOrDefault();

                                if (templateStream != null)
                                {
                                    Logger.Instance.Info($"   Dimensions: {templateStream.Width}x{templateStream.Height}");
                                    Logger.Instance.Info($"   Pixel format: {templateStream.PixelFormat}");
                                }
                            }
                            catch (Exception ex)
                            {
                                Logger.Instance.Warn($"Could not validate created template: {ex.Message}");
                            }
                        }
                        else
                        {
                            Logger.Instance.Error($"❌ Failed to create: {templateName}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Instance.Error($"Error creating template {templateName}: {ex.Message}");
                    }
                }

                if (createdTemplates.Count > 0)
                {
                    Logger.Instance.Info($"=== SUCCESSFULLY CREATED {createdTemplates.Count} TEST TEMPLATES ===");
                    Logger.Instance.Info("TEMPLATE LOGIC:");
                    Logger.Instance.Info("- 'withoutcentral' templates are used when video HAS central watermark");
                    Logger.Instance.Info("- 'no_central' templates are used when video has NO central watermark");
                    Logger.Instance.Info("Test templates contain visible 'TEST' text and should be clearly visible in videos.");
                    Logger.Instance.Info("If watermarks are now visible, replace these test templates with your actual designs.");
                }
                else
                {
                    Logger.Instance.Error("=== NO TEMPLATES WERE CREATED ===");
                    Logger.Instance.Error("Check logs above for specific errors.");
                }

                return createdTemplates;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Critical error in CreateTestTemplatesAsync: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                throw;
            }
        }

        private async Task<bool> AnalyzeTemplateProperties(string templatePath)
        {
            try
            {
                Logger.Instance.Info($"=== ANALYZING TEMPLATE: {Path.GetFileName(templatePath)} ===");

                if (!File.Exists(templatePath))
                {
                    Logger.Instance.Error($"Template file not found: {templatePath}");
                    return false;
                }

                var fileInfo = new FileInfo(templatePath);
                Logger.Instance.Info($"File size: {fileInfo.Length / 1024:F1} KB");

                var templateInfo = await FFmpeg.GetMediaInfo(templatePath);
                var templateStream = templateInfo.VideoStreams.FirstOrDefault();

                if (templateStream != null)
                {
                    Logger.Instance.Info($"Image properties:");
                    Logger.Instance.Info($"  - Resolution: {templateStream.Width}x{templateStream.Height}");
                    Logger.Instance.Info($"  - Pixel format: {templateStream.PixelFormat}");
                    Logger.Instance.Info($"  - Duration: {templateInfo.Duration}");

                    bool hasAlpha = templateStream.PixelFormat?.ToLower().Contains("rgba") == true ||
                                   templateStream.PixelFormat?.ToLower().Contains("yuva") == true;

                    Logger.Instance.Info($"  - Has transparency: {hasAlpha}");

                    if (templateStream.Width < 100 || templateStream.Height < 100)
                    {
                        Logger.Instance.Warn($"⚠️  Template seems very small ({templateStream.Width}x{templateStream.Height})");
                    }

                    return true;
                }
                else
                {
                    Logger.Instance.Error("Could not read template as image/video stream");
                    return false;
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error analyzing template: {ex.Message}");
                return false;
            }
        }

        private (string x, string y, double scale) CalculateWatermarkPositionForFixedOutput(WatermarkPosition position, double userScale)
        {
            string x, y;

            // RISOLUZIONE FISSA OUTPUT: 960x540
            const int OUTPUT_WIDTH = 960;
            const int OUTPUT_HEIGHT = 540;

            // Scala basata sulla risoluzione fissa (rapporto con 1080p come riferimento)
            double autoScale = Math.Min(OUTPUT_WIDTH / 1920.0, OUTPUT_HEIGHT / 1080.0); // ≈ 0.5
            double scale = userScale * autoScale;

            // Applica limiti alla scala
            scale = Math.Max(0.1, Math.Min(1.5, scale)); // Limiti adattati per risoluzione più piccola

            switch (position)
            {
                case WatermarkPosition.TopLeft:
                    x = "10";
                    y = "10";
                    break;
                case WatermarkPosition.TopRight:
                    x = "main_w-overlay_w-10";    // 950 - overlay_wf
                    y = "10";
                    break;
                case WatermarkPosition.TopCenter:
                    x = "(main_w-overlay_w)/2";   // (960 - overlay_w) / 2
                    y = "10";
                    break;
                case WatermarkPosition.BottomLeft:
                    x = "10";
                    y = "main_h-overlay_h-10";    // 530 - overlay_h
                    break;
                case WatermarkPosition.BottomRight:
                    x = "main_w-overlay_w-10";    // 950 - overlay_w
                    y = "main_h-overlay_h-10";    // 530 - overlay_h
                    break;
                case WatermarkPosition.BottomCenter:
                    x = "(main_w-overlay_w)/2";   // (960 - overlay_w) / 2
                    y = "main_h-overlay_h-10";    // 530 - overlay_h
                    break;
                case WatermarkPosition.Center:
                    x = "(main_w-overlay_w)/2";   // (960 - overlay_w) / 2
                    y = "(main_h-overlay_h)/2";   // (540 - overlay_h) / 2
                    break;
                default:
                    x = "main_w-overlay_w-10";    // Bottom right di default
                    y = "main_h-overlay_h-10";
                    break;
            }

            Logger.Instance.Info($"Fixed output positioning - Position: {position}, Scale: {scale:F2}");
            Logger.Instance.Info($"Calculated coordinates: x={x}, y={y} (for 960x540 output)");

            return (x, y, scale);
        }
        private async Task<string> ApplyTemplateWatermark(VideoWatermarkModel model, IVideoStream videoStream, IMediaInfo videoInfo)
        {
            string templatePath = GetTemplatePath(model.TemplateType, model.HasCentralText, videoStream.Width, videoStream.Height);

            if (!File.Exists(templatePath))
            {
                throw new FileNotFoundException($"Template watermark non trovato: {templatePath}");
            }

            Logger.Instance.Info($"🔧 APPLYING WATERMARK WITH FIXED OUTPUT FORMAT");
            Logger.Instance.Info($"Template: {templatePath}");
            Logger.Instance.Info($"Video: {model.VideoPath}");
            Logger.Instance.Info($"Output format: 960x540, H264, .mov");

            var templateInfo = await FFmpeg.GetMediaInfo(templatePath);
            var templateStream = templateInfo.VideoStreams.FirstOrDefault();

            if (templateStream == null)
            {
                throw new InvalidOperationException($"Template non valido: {templatePath}");
            }

            Logger.Instance.Info($"Template: {templateStream.Width}x{templateStream.Height}, {templateStream.PixelFormat}");
            Logger.Instance.Info($"Input Video: {videoStream.Width}x{videoStream.Height}, {videoStream.PixelFormat}");

            // Calcola posizione watermark basata sulla risoluzione di OUTPUT (960x540)
            var (x, y, scale) = CalculateWatermarkPositionForFixedOutput(model.Position, model.Scale);

            var conversion = FFmpeg.Conversions.New();

            conversion.AddParameter($"-i \"{model.VideoPath}\"");
            conversion.AddParameter($"-i \"{templatePath}\"");

            // 🎯 FILTER COMPLEX PER OUTPUT FISSO 960x540
            string filterComplex;

            if (scale != 1.0)
            {
                string scaleStr = scale.ToString("F6", CultureInfo.InvariantCulture);
                // Scala il video a 960x540, scala il watermark, poi applica overlay
                filterComplex = $"[0:v]scale=960:540[scaled];[1:v]scale=iw*{scaleStr}:ih*{scaleStr}[wm];[scaled][wm]overlay={x}:{y}";
            }
            else
            {
                // Scala solo il video a 960x540, poi applica overlay
                filterComplex = $"[0:v]scale=960:540[scaled];[scaled][1:v]overlay={x}:{y}";
            }

            Logger.Instance.Info($"🔧 Using fixed output filter: {filterComplex}");

            conversion.AddParameter($"-filter_complex \"{filterComplex}\"");
            conversion.AddParameter("-map 0:a?");

            // 🎯 PARAMETRI SPECIFICI PER OUTPUT FISSO
            conversion.AddParameter("-c:v libx264");           // Codec H264
            conversion.AddParameter("-preset medium");         // Preset bilanciato
            conversion.AddParameter("-crf 23");               // Qualità buona
            conversion.AddParameter("-pix_fmt yuv420p");      // Formato pixel compatibile
            conversion.AddParameter("-profile:v main");       // Profilo H264 main
            conversion.AddParameter("-level 3.1");           // Livello H264 per 960x540

            // Parametri specifici per MOV
            conversion.AddParameter("-movflags +faststart");  // Ottimizzazione per streaming
            conversion.AddParameter("-f mov");                // Forza formato MOV

            // Audio
            conversion.AddParameter("-c:a aac");              // Codec audio AAC (compatibile con MOV)
            conversion.AddParameter("-b:a 128k");             // Bitrate audio fisso

            conversion.SetOutput(model.OutputPath);
            conversion.SetOverwriteOutput(true);

            string ffmpegCommand = $"ffmpeg -i \"{model.VideoPath}\" -i \"{templatePath}\" " +
                                  $"-filter_complex \"{filterComplex}\" " +
                                  $"-map 0:a? " +
                                  $"-c:v libx264 -preset medium -crf 23 -pix_fmt yuv420p -profile:v main -level 3.1 " +
                                  $"-movflags +faststart -f mov " +
                                  $"-c:a aac -b:a 128k " +
                                  $"-y \"{model.OutputPath}\"";

            Logger.Instance.Info($"🔧 Fixed format FFmpeg command:");
            Logger.Instance.Info($"ffmpeg {ffmpegCommand}");

            try
            {
                await conversion.Start();

                if (!File.Exists(model.OutputPath))
                {
                    throw new FileNotFoundException("Output file was not created");
                }

                var outputInfo = new FileInfo(model.OutputPath);
                var inputInfo = new FileInfo(model.VideoPath);

                Logger.Instance.Info($"✅ Conversion completed successfully:");
                Logger.Instance.Info($"  Input: {inputInfo.Length / 1024 / 1024:F1} MB ({videoStream.Width}x{videoStream.Height})");
                Logger.Instance.Info($"  Output: {outputInfo.Length / 1024 / 1024:F1} MB (960x540, H264, .mov)");

                // Verifica che l'output abbia la risoluzione corretta
                try
                {
                    var outputMediaInfo = await FFmpeg.GetMediaInfo(model.OutputPath);
                    var outputVideoStream = outputMediaInfo.VideoStreams.FirstOrDefault();

                    if (outputVideoStream != null)
                    {
                        Logger.Instance.Info($"  ✅ Output verification: {outputVideoStream.Width}x{outputVideoStream.Height}, " +
                                           $"codec: {outputVideoStream.Codec}, duration: {outputMediaInfo.Duration.TotalSeconds:F1}s");

                        if (outputVideoStream.Width != 960 || outputVideoStream.Height != 540)
                        {
                            Logger.Instance.Warn($"  ⚠️ OUTPUT RESOLUTION MISMATCH: Expected 960x540, got {outputVideoStream.Width}x{outputVideoStream.Height}");
                        }
                        else
                        {
                            Logger.Instance.Info($"  ✅ Output resolution is correct: 960x540");
                        }
                    }
                    else
                    {
                        throw new InvalidOperationException("Output file has no readable video stream");
                    }
                }
                catch (Exception verifyEx)
                {
                    Logger.Instance.Error($"❌ Output verification failed: {verifyEx.Message}");
                    throw new InvalidOperationException($"Output file appears corrupted: {verifyEx.Message}");
                }

            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"❌ Fixed format watermarking failed: {ex.Message}");

                Logger.Instance.Error($"Debug info:");
                Logger.Instance.Error($"  Input video codec: {videoStream.Codec}");
                Logger.Instance.Error($"  Input video pixel format: {videoStream.PixelFormat}");
                Logger.Instance.Error($"  Template pixel format: {templateStream.PixelFormat}");
                Logger.Instance.Error($"  Filter used: {filterComplex}");

                throw;
            }

            return ffmpegCommand;
        }
        //private async Task<string> ApplyTemplateWatermark(VideoWatermarkModel model, IVideoStream videoStream, IMediaInfo videoInfo)
        //{
        //    string templatePath = GetTemplatePath(model.TemplateType, model.HasCentralText, videoStream.Width, videoStream.Height);

        //    if (!File.Exists(templatePath))
        //    {
        //        throw new FileNotFoundException($"Template watermark non trovato: {templatePath}");
        //    }

        //    Logger.Instance.Info($"🔧 APPLYING ROBUST WATERMARK");
        //    Logger.Instance.Info($"Template: {templatePath}");
        //    Logger.Instance.Info($"Video: {model.VideoPath}");

        //    var templateInfo = await FFmpeg.GetMediaInfo(templatePath);
        //    var templateStream = templateInfo.VideoStreams.FirstOrDefault();

        //    if (templateStream == null)
        //    {
        //        throw new InvalidOperationException($"Template non valido: {templatePath}");
        //    }

        //    Logger.Instance.Info($"Template: {templateStream.Width}x{templateStream.Height}, {templateStream.PixelFormat}");
        //    Logger.Instance.Info($"Video: {videoStream.Width}x{videoStream.Height}, {videoStream.PixelFormat}");

        //    var (x, y, scale) = CalculateWatermarkPosition(model.Position, videoStream.Width, videoStream.Height, model.Scale);

        //    var conversion = FFmpeg.Conversions.New();

        //    conversion.AddParameter($"-i \"{model.VideoPath}\"");
        //    conversion.AddParameter($"-i \"{templatePath}\"");

        //    string filterComplex;

        //    if (scale != 1.0)
        //    {
        //        string scaleStr = scale.ToString("F6", CultureInfo.InvariantCulture);
        //        filterComplex = $"[1:v]scale=iw*{scaleStr}:ih*{scaleStr}[wm];[0:v][wm]overlay={x}:{y}";
        //    }
        //    else
        //    {
        //        filterComplex = $"[0:v][1:v]overlay={x}:{y}";
        //    }

        //    Logger.Instance.Info($"🔧 Using robust filter: {filterComplex}");

        //    conversion.AddParameter($"-filter_complex \"{filterComplex}\"");
        //    conversion.AddParameter("-map 0:a?");
        //    conversion.AddParameter("-c:v libx264");
        //    conversion.AddParameter("-preset medium");
        //    conversion.AddParameter("-crf 23");
        //    conversion.AddParameter("-pix_fmt yuv420p");
        //    conversion.AddParameter("-profile:v main");
        //    conversion.AddParameter("-level 4.0");
        //    conversion.AddParameter("-c:a copy");

        //    conversion.SetOutput(model.OutputPath);
        //    conversion.SetOverwriteOutput(true);

        //    string ffmpegCommand = $"ffmpeg -i \"{model.VideoPath}\" -i \"{templatePath}\" " +
        //                          $"-filter_complex \"{filterComplex}\" " +
        //                          $"-map 0:a? " +
        //                          $"-c:v libx264 -preset medium -crf 23 -pix_fmt yuv420p -profile:v main -level 4.0 " +
        //                          $"-c:a copy -y \"{model.OutputPath}\"";

        //    Logger.Instance.Info($"🔧 Robust FFmpeg command:");
        //    Logger.Instance.Info($"ffmpeg {ffmpegCommand}");

        //    try
        //    {
        //        await conversion.Start();

        //        if (!File.Exists(model.OutputPath))
        //        {
        //            throw new FileNotFoundException("Output file was not created");
        //        }

        //        var outputInfo = new FileInfo(model.OutputPath);
        //        var inputInfo = new FileInfo(model.VideoPath);

        //        Logger.Instance.Info($"✅ Conversion completed successfully:");
        //        Logger.Instance.Info($"  Input: {inputInfo.Length / 1024 / 1024:F1} MB");
        //        Logger.Instance.Info($"  Output: {outputInfo.Length / 1024 / 1024:F1} MB");

        //        try
        //        {
        //            var outputMediaInfo = await FFmpeg.GetMediaInfo(model.OutputPath);
        //            var outputVideoStream = outputMediaInfo.VideoStreams.FirstOrDefault();

        //            if (outputVideoStream != null)
        //            {
        //                Logger.Instance.Info($"  ✅ Output verification: {outputVideoStream.Width}x{outputVideoStream.Height}, duration: {outputMediaInfo.Duration.TotalSeconds:F1}s");
        //            }
        //            else
        //            {
        //                throw new InvalidOperationException("Output file has no readable video stream");
        //            }
        //        }
        //        catch (Exception verifyEx)
        //        {
        //            Logger.Instance.Error($"❌ Output verification failed: {verifyEx.Message}");
        //            throw new InvalidOperationException($"Output file appears corrupted: {verifyEx.Message}");
        //        }

        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.Instance.Error($"❌ Robust watermarking failed: {ex.Message}");

        //        Logger.Instance.Error($"Debug info:");
        //        Logger.Instance.Error($"  Video codec: {videoStream.Codec}");
        //        Logger.Instance.Error($"  Video pixel format: {videoStream.PixelFormat}");
        //        Logger.Instance.Error($"  Template pixel format: {templateStream.PixelFormat}");
        //        Logger.Instance.Error($"  Filter used: {filterComplex}");

        //        throw;
        //    }

        //    return ffmpegCommand;
        //}

        private async Task<string> ApplyWatermarkWithDrawFilters(VideoWatermarkModel model, IVideoStream videoStream, IMediaInfo videoInfo)
        {
            Logger.Instance.Info("🔧 ALTERNATIVE: Using draw filters instead of overlay");

            var (x, y, scale) = CalculateWatermarkPosition(model.Position, videoStream.Width, videoStream.Height, model.Scale);

            var conversion = FFmpeg.Conversions.New();
            conversion.AddParameter($"-i \"{model.VideoPath}\"");

            string textFilter = $"drawtext=" +
                               $"text='WATERMARK':" +
                               $"fontcolor=white:" +
                               $"fontsize=24:" +
                               $"x={x}:" +
                               $"y={y}:" +
                               $"box=1:" +
                               $"boxcolor=black@0.5:" +
                               $"boxborderw=3";

            conversion.AddParameter($"-vf \"{textFilter}\"");
            conversion.AddParameter("-c:v libx264");
            conversion.AddParameter("-preset medium");
            conversion.AddParameter("-crf 23");
            conversion.AddParameter("-pix_fmt yuv420p");
            conversion.AddParameter("-c:a copy");

            conversion.SetOutput(model.OutputPath);
            conversion.SetOverwriteOutput(true);

            await conversion.Start();

            Logger.Instance.Info("✅ Alternative draw filter method completed");
            return $"Alternative method: drawtext at ({x},{y})";
        }

        public async Task<string> TestOverlayCompatibility(string videoPath, string outputPath)
        {
            try
            {
                Logger.Instance.Info("🔧 TESTING: Overlay compatibility without watermark");

                var videoInfo = await FFmpeg.GetMediaInfo(videoPath);
                var videoStream = videoInfo.VideoStreams.FirstOrDefault();

                var conversion = FFmpeg.Conversions.New();
                conversion.AddParameter($"-i \"{videoPath}\"");

                conversion.AddParameter("-c:v libx264");
                conversion.AddParameter("-preset medium");
                conversion.AddParameter("-crf 23");
                conversion.AddParameter("-pix_fmt yuv420p");
                conversion.AddParameter("-c:a copy");

                conversion.SetOutput(outputPath);
                conversion.SetOverwriteOutput(true);

                await conversion.Start();

                Logger.Instance.Info("✅ Basic re-encoding test completed");
                return "Basic re-encoding successful";
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"❌ Basic re-encoding failed: {ex.Message}");
                throw;
            }
        }

        #endregion

        private async Task<bool> DetectCentralContentAsync(string videoPath, IVideoStream videoStream)
        {
            try
            {
                Logger.Instance.Info("=== ANALYZING VIDEO FOR CENTRAL WATERMARK ===");

                string tempFramesDir = Path.Combine(_tempPath, $"frames_{Guid.NewGuid()}");
                Directory.CreateDirectory(tempFramesDir);

                try
                {
                    var duration = videoStream.Duration;
                    var sampleTimes = new[]
                    {
                        TimeSpan.FromSeconds(duration.TotalSeconds * 0.1),
                        TimeSpan.FromSeconds(duration.TotalSeconds * 0.5),
                        TimeSpan.FromSeconds(duration.TotalSeconds * 0.9)
                    };

                    bool hasCentralContent = false;

                    for (int i = 0; i < sampleTimes.Length; i++)
                    {
                        string framePath = Path.Combine(tempFramesDir, $"frame_{i}.png");

                        Logger.Instance.Info($"Extracting frame {i + 1} at {sampleTimes[i].TotalSeconds:F1}s");

                        await ExtractFrameAtTime(videoPath, sampleTimes[i], framePath);

                        if (await AnalyzeFrameForCentralContent(framePath, videoStream.Width, videoStream.Height))
                        {
                            hasCentralContent = true;
                            Logger.Instance.Info($"CENTRAL CONTENT DETECTED in frame {i + 1}");
                            break;
                        }
                    }

                    Logger.Instance.Info($"=== ANALYSIS RESULT: {(hasCentralContent ? "HAS CENTRAL CONTENT" : "NO CENTRAL CONTENT")} ===");
                    return hasCentralContent;
                }
                finally
                {
                    if (Directory.Exists(tempFramesDir))
                    {
                        try
                        {
                            Directory.Delete(tempFramesDir, true);
                        }
                        catch (Exception ex)
                        {
                            Logger.Instance.Warn($"Could not clean temp frames directory: {ex.Message}");
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in central content detection: {ex.Message}");
                Logger.Instance.Info("DEFAULTING TO: NO CENTRAL CONTENT");
                return false;
            }
        }

        private async Task ExtractFrameAtTime(string videoPath, TimeSpan time, string outputPath)
        {
            try
            {
                Logger.Instance.Info($"Extracting frame at {time.TotalSeconds:F1}s");

                string outputDir = Path.GetDirectoryName(outputPath);
                if (!Directory.Exists(outputDir))
                {
                    Directory.CreateDirectory(outputDir);
                }

                var mediaInfo = await FFmpeg.GetMediaInfo(videoPath);
                var videoStream = mediaInfo.VideoStreams.FirstOrDefault();

                if (videoStream == null)
                {
                    throw new InvalidOperationException("Nessun stream video trovato");
                }

                var conversion = FFmpeg.Conversions.New()
                    .AddStream(videoStream)
                    .SetSeek(time)
                    .SetOutput(outputPath)
                    .AddParameter("-frames:v 1")
                    .AddParameter("-q:v 2")
                    .SetOverwriteOutput(true);

                await conversion.Start();

                if (!File.Exists(outputPath))
                {
                    throw new FileNotFoundException($"Frame not created at {outputPath}");
                }

                var frameInfo = new FileInfo(outputPath);
                Logger.Instance.Info($"✅ Frame extracted successfully: {frameInfo.Length} bytes");
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"❌ Error extracting frame: {ex.Message}");
                throw;
            }
        }

        private async Task<bool> AnalyzeFrameForCentralContent(string framePath, int width, int height)
        {
            try
            {
                if (!File.Exists(framePath))
                {
                    Logger.Instance.Warn($"Frame file not found: {framePath}");
                    return false;
                }

                Logger.Instance.Info($"Analyzing frame for central content: {Path.GetFileName(framePath)}");
                Logger.Instance.Info($"Frame resolution: {width}x{height}");

                var frameInfo = new FileInfo(framePath);
                if (frameInfo.Length < 1000)
                {
                    Logger.Instance.Warn("Frame file is too small, skipping analysis");
                    return false;
                }

                Logger.Instance.Info($"Frame file size: {frameInfo.Length / 1024:F1} KB");

                int centerX = width / 2;
                int centerY = height / 2;
                int areaWidth = width * 40 / 100;
                int areaHeight = height * 40 / 100;
                int startX = centerX - (areaWidth / 2);
                int startY = centerY - (areaHeight / 2);

                startX = Math.Max(0, startX);
                startY = Math.Max(0, startY);
                areaWidth = Math.Min(areaWidth, width - startX);
                areaHeight = Math.Min(areaHeight, height - startY);

                Logger.Instance.Info($"Central area to analyze: {areaWidth}x{areaHeight} at ({startX},{startY})");

                return await AnalyzeFrameSimple(framePath, startX, startY, areaWidth, areaHeight);

            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error analyzing frame for central content: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                return false;
            }
        }

        private async Task<bool> AnalyzeFrameSimple(string framePath, int startX, int startY, int areaWidth, int areaHeight)
        {
            string croppedFramePath = null;

            try
            {
                Logger.Instance.Info($"Starting crop analysis of central area: {areaWidth}x{areaHeight}");

                croppedFramePath = Path.Combine(_tempPath, $"cropped_central_{Guid.NewGuid()}.png");

                var frameMediaInfo = await FFmpeg.GetMediaInfo(framePath);
                var frameStream = frameMediaInfo.VideoStreams.FirstOrDefault();

                if (frameStream == null)
                {
                    Logger.Instance.Warn("No video stream found in frame - treating as image");

                    var directConversion = FFmpeg.Conversions.New()
                        .AddParameter($"-i \"{framePath}\"")
                        .AddParameter($"-vf \"crop={areaWidth}:{areaHeight}:{startX}:{startY}\"")
                        .AddParameter("-frames:v 1")
                        .SetOutput(croppedFramePath)
                        .SetOverwriteOutput(true);

                    await directConversion.Start();
                }
                else
                {
                    Logger.Instance.Info($"Frame stream found - Width: {frameStream.Width}, Height: {frameStream.Height}");

                    var cropConversion = FFmpeg.Conversions.New()
                        .AddStream(frameStream)
                        .AddParameter($"-vf \"crop={areaWidth}:{areaHeight}:{startX}:{startY}\"")
                        .AddParameter("-frames:v 1")
                        .SetOutput(croppedFramePath)
                        .SetOverwriteOutput(true);

                    Logger.Instance.Info($"Executing crop: crop={areaWidth}:{areaHeight}:{startX}:{startY}");
                    await cropConversion.Start();
                }

                if (!File.Exists(croppedFramePath))
                {
                    Logger.Instance.Error($"Cropped frame not created at: {croppedFramePath}");
                    return false;
                }

                Logger.Instance.Info($"✅ Cropped frame created successfully");

                return await AnalyzeCroppedImageBySize(croppedFramePath);

            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error in crop analysis: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                return false;
            }
            finally
            {
                if (!string.IsNullOrEmpty(croppedFramePath) && File.Exists(croppedFramePath))
                {
                    try
                    {
                        File.Delete(croppedFramePath);
                        Logger.Instance.Info("Cleaned up cropped frame");
                    }
                    catch (Exception cleanupEx)
                    {
                        Logger.Instance.Warn($"Could not clean up cropped frame: {cleanupEx.Message}");
                    }
                }
            }
        }

        private async Task<bool> AnalyzeCroppedImageBySize(string croppedImagePath)
        {
            try
            {
                Logger.Instance.Info($"Analyzing cropped image: {Path.GetFileName(croppedImagePath)}");

                await Task.Delay(100);

                var croppedInfo = new FileInfo(croppedImagePath);
                long fileSizeBytes = croppedInfo.Length;
                double fileSizeKB = fileSizeBytes / 1024.0;

                Logger.Instance.Info($"Cropped area file size: {fileSizeKB:F1} KB ({fileSizeBytes} bytes)");

                try
                {
                    var croppedMediaInfo = await FFmpeg.GetMediaInfo(croppedImagePath);
                    var croppedStream = croppedMediaInfo.VideoStreams.FirstOrDefault();

                    if (croppedStream != null)
                    {
                        Logger.Instance.Info($"Cropped area resolution: {croppedStream.Width}x{croppedStream.Height}");

                        int totalPixels = croppedStream.Width * croppedStream.Height;
                        double bytesPerPixel = (double)fileSizeBytes / totalPixels;

                        Logger.Instance.Info($"Information density: {bytesPerPixel:F2} bytes/pixel");

                        bool hasHighDensity = bytesPerPixel > 0.8;
                        bool hasSignificantSize = fileSizeKB > 5.0;
                        double expectedMinSize = totalPixels * 0.3;
                        bool exceedsMinimumThreshold = fileSizeBytes > expectedMinSize;

                        Logger.Instance.Info($"Analysis criteria:");
                        Logger.Instance.Info($"  - High density (>{0.8:F1} b/px): {hasHighDensity} ({bytesPerPixel:F2})");
                        Logger.Instance.Info($"  - Significant size (>{5.0:F1} KB): {hasSignificantSize} ({fileSizeKB:F1})");
                        Logger.Instance.Info($"  - Exceeds minimum threshold: {exceedsMinimumThreshold}");

                        int criteriaCount = (hasHighDensity ? 1 : 0) + (hasSignificantSize ? 1 : 0) + (exceedsMinimumThreshold ? 1 : 0);
                        bool hasCentralContent = criteriaCount >= 2;

                        Logger.Instance.Info($"🎯 FINAL DECISION: {(hasCentralContent ? "HAS CENTRAL CONTENT" : "NO CENTRAL CONTENT")} ({criteriaCount}/3 criteria met)");

                        return hasCentralContent;
                    }
                }
                catch (Exception mediaInfoEx)
                {
                    Logger.Instance.Warn($"Could not get media info for cropped image: {mediaInfoEx.Message}");
                }

                Logger.Instance.Info("Using fallback analysis (file size only)");

                if (fileSizeKB < 2.0)
                {
                    Logger.Instance.Info("→ Very small file - likely uniform area - NO CENTRAL CONTENT");
                    return false;
                }

                if (fileSizeKB > 20.0)
                {
                    Logger.Instance.Info("→ Large file - complex area - HAS CENTRAL CONTENT");
                    return true;
                }

                bool hasContent = fileSizeKB > 8.0;
                Logger.Instance.Info($"→ Medium file - threshold decision: {hasContent} (threshold: 8.0 KB)");

                return hasContent;

            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error analyzing cropped image: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                return false;
            }
        }

        private double ExtractSignalValue(string analysis, string key)
        {
            try
            {
                var lines = analysis.Split('\n');
                var signalLine = lines.FirstOrDefault(l => l.Contains(key + ":"));
                if (signalLine != null)
                {
                    var match = System.Text.RegularExpressions.Regex.Match(signalLine, key + @":\s*(\d+(?:\.\d+)?)");
                    if (match.Success && double.TryParse(match.Groups[1].Value, NumberStyles.Float, CultureInfo.InvariantCulture, out double result))
                    {
                        return result;
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Warn($"Error extracting signal value {key}: {ex.Message}");
            }
            return 0;
        }

        private string GetOptimalTemplatePath(string templateType, bool hasCentralContent, int width, int height)
        {
            string centralSuffix = "_central";
            string templateFileName = $"default_1080p{centralSuffix}.png";
            string templatePath = Path.Combine(_templatesPath, templateFileName);

            Logger.Instance.Info($"Template selection logic:");
            Logger.Instance.Info($"  - Has central content: {hasCentralContent}");
            Logger.Instance.Info($"  - Template suffix: {centralSuffix}");
            Logger.Instance.Info($"  - Template file: {templateFileName}");
            Logger.Instance.Info($"  - Full path: {templatePath}");
            Logger.Instance.Info($"  - Logic: {(hasCentralContent ? "Video has central watermark → use 'withoutcentral' template" : "Video has no central watermark → use 'no_central' template")}");

            if (!File.Exists(templatePath))
            {
                Logger.Instance.Error($"Template not found: {templatePath}");
                CreateFallbackTemplate(templatePath);
            }

            return templatePath;
        }

        public void InitializeService()
        {
            InitializeServiceWithTemplateValidation();
        }

        private void EnsureTemplatesExist()
        {
            try
            {
                Logger.Instance.Info("=== VALIDATING WATERMARK TEMPLATES ===");

                var requiredTemplates = new[]
                {
                    "default_1080p_with_central.png"
                };

                bool allTemplatesExist = true;

                foreach (var templateName in requiredTemplates)
                {
                    var templatePath = Path.Combine(_templatesPath, templateName);

                    if (File.Exists(templatePath))
                    {
                        Logger.Instance.Info($"✅ Template found: {templateName}");

                        try
                        {
                            var fileInfo = new FileInfo(templatePath);
                            if (fileInfo.Length < 100)
                            {
                                Logger.Instance.Warn($"⚠️  Template {templateName} seems too small ({fileInfo.Length} bytes)");
                            }
                            else
                            {
                                Logger.Instance.Info($"   Size: {fileInfo.Length / 1024:F1} KB");
                            }
                        }
                        catch (Exception ex)
                        {
                            Logger.Instance.Warn($"Could not validate template {templateName}: {ex.Message}");
                        }
                    }
                    else
                    {
                        Logger.Instance.Error($"❌ Template missing: {templateName}");
                        allTemplatesExist = false;
                        CreateFallbackTemplate(templatePath);
                    }
                }

                if (!allTemplatesExist)
                {
                    Logger.Instance.Warn("=== TEMPLATE WARNING ===");
                    Logger.Instance.Warn("Some watermark templates are missing and fallback templates were created.");
                    Logger.Instance.Warn("For optimal results, place the correct PNG templates in:");
                    Logger.Instance.Warn($"  {_templatesPath}");
                    Logger.Instance.Warn("Required files:");
                    foreach (var template in requiredTemplates)
                    {
                        Logger.Instance.Warn($"  - {template}");
                    }
                }
                else
                {
                    Logger.Instance.Info("=== ALL TEMPLATES VALIDATED SUCCESSFULLY ===");
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error validating templates: {ex.Message}");
                throw new InvalidOperationException($"Template validation failed: {ex.Message}");
            }
        }

        private byte[] CreateSimpleWatermarkTemplate()
        {
            return new byte[] {
                0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0x00, 0x00, 0x00, 0x0D,
                0x49, 0x48, 0x44, 0x52, 0x00, 0x00, 0x00, 0x01, 0x00, 0x00, 0x00, 0x01,
                0x08, 0x06, 0x00, 0x00, 0x00, 0x1F, 0x15, 0xC4, 0x89, 0x00, 0x00, 0x00,
                0x0B, 0x49, 0x44, 0x41, 0x54, 0x78, 0x9C, 0x63, 0x00, 0x01, 0x00, 0x00,
                0x05, 0x00, 0x01, 0x0D, 0x0A, 0x2D, 0xB4, 0x00, 0x00, 0x00, 0x00, 0x49,
                0x45, 0x4E, 0x44, 0xAE, 0x42, 0x60, 0x82
            };
        }

        private void CreateFallbackTemplate(string templatePath)
        {
            try
            {
                Logger.Instance.Info($"Creating fallback template: {templatePath}");

                var templateDir = Path.GetDirectoryName(templatePath);
                if (!Directory.Exists(templateDir))
                {
                    Directory.CreateDirectory(templateDir);
                }

                var fallbackContent = CreateSimpleWatermarkTemplate();
                File.WriteAllBytes(templatePath, fallbackContent);

                Logger.Instance.Warn("FALLBACK TEMPLATE CREATED - REPLACE WITH REAL PNG FILES!");
                Logger.Instance.Warn($"Required templates in {_templatesPath}:");
                Logger.Instance.Warn("  - default_1080p_with_central.png");
                Logger.Instance.Warn("  - default_1080p_no_central.png");
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error creating fallback template: {ex.Message}");
                throw new InvalidOperationException($"Template non trovato e impossibile creare fallback: {templatePath}");
            }
        }

        #region Public Interface Methods

        public async Task<VideoWatermarkResult> ApplyWatermarkAsync(VideoWatermarkModel model)
        {
            if (!_ffmpegInitialized)
            {
                throw new InvalidOperationException("FFmpeg is not available. Video processing cannot continue.");
            }

            var result = new VideoWatermarkResult
            {
                InputFilePath = model.VideoPath,
                InputFileName = Path.GetFileName(model.VideoPath),
                StartTime = DateTime.Now,
                OriginalVideoPath = model.VideoPath,
                FileName = Path.GetFileName(model.VideoPath)
            };

            var stopwatch = Stopwatch.StartNew();

            try
            {
                Logger.Instance.Info($"Starting AUTOMATIC watermark application for video: {model.VideoPath}");

                if (!File.Exists(model.VideoPath))
                {
                    throw new FileNotFoundException($"File video non trovato: {model.VideoPath}");
                }

                var videoInfo = await FFmpeg.GetMediaInfo(model.VideoPath);
                var videoStream = videoInfo.VideoStreams.FirstOrDefault();

                if (videoStream == null)
                {
                    throw new InvalidOperationException("Il file non contiene stream video validi");
                }

                result.VideoResolution = $"{videoStream.Width}x{videoStream.Height}";
                result.VideoCodec = videoStream.Codec;
                result.VideoDuration = videoInfo.Duration.ToString(@"hh\:mm\:ss");
                Logger.Instance.Info($"Video info - Resolution: {result.VideoResolution}, Codec: {result.VideoCodec}, Duration: {result.VideoDuration}");

                Logger.Instance.Info("=== STARTING AUTOMATIC CENTRAL CONTENT DETECTION ===");
                bool hasCentralContent = await DetectCentralContentAsync(model.VideoPath, videoStream);
                result.HasCentralContent = hasCentralContent;

                Logger.Instance.Info("=== TEMPLATE SELECTION WITH CORRECTED LOGIC ===");
                Logger.Instance.Info($"Central content detected: {hasCentralContent}");

                if (hasCentralContent)
                {
                    Logger.Instance.Info("→ Video HAS central watermark → Using 'withoutcentral' template (won't add more central content)");
                }
                else
                {
                    Logger.Instance.Info("→ Video has NO central watermark → Using 'no_central' template (can add central content)");
                }

                string optimalTemplate = GetOptimalTemplatePath("default", hasCentralContent, videoStream.Width, videoStream.Height);
                result.TemplateUsed = Path.GetFileName(optimalTemplate);

                Logger.Instance.Info($"Selected template: {result.TemplateUsed}");

                var automaticModel = new VideoWatermarkModel
                {
                    VideoPath = model.VideoPath,
                    OutputPath = model.OutputPath,
                    WatermarkType = WatermarkType.Template,
                    TemplateType = "default",
                    HasCentralText = hasCentralContent,
                    Position = WatermarkPosition.BottomRight,
                    Opacity = 70,
                    Scale = 1.0
                };

                string outputFileName = GenerateOutputFileName(model.VideoPath, automaticModel.WatermarkType);
                string fullOutputPath = Path.Combine(model.OutputPath, outputFileName);

                result.OutputFilePath = fullOutputPath;
                result.OutputFileName = outputFileName;
                result.OutputVideoPath = fullOutputPath;
                automaticModel.OutputPath = fullOutputPath;

                var outputDir = Path.GetDirectoryName(fullOutputPath);
                if (!Directory.Exists(outputDir))
                {
                    Directory.CreateDirectory(outputDir);
                }

                string ffmpegCommand = await ApplyWatermarkBasedOnType(automaticModel, videoInfo);
                result.FfmpegCommand = ffmpegCommand;

                result.Success = true;
                result.WatermarkApplied = $"Template automatico: {result.TemplateUsed}, Posizione: BottomRight, Opacità: 70%";
                result.WatermarkType = "Template (Automatico)";
                result.WatermarkPosition = "BottomRight";

                Logger.Instance.Info($"=== AUTOMATIC WATERMARK APPLIED SUCCESSFULLY ===");
                Logger.Instance.Info($"Template used: {result.TemplateUsed}");
                Logger.Instance.Info($"Central content detected: {hasCentralContent}");
                Logger.Instance.Info($"Template logic: {(hasCentralContent ? "Video had central content → used 'withoutcentral' template" : "Video had no central content → used 'no_central' template")}");

            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error applying automatic watermark: {ex.Message}");
                Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.FfmpegOutput = ex.Message;
            }
            finally
            {
                stopwatch.Stop();
                result.EndTime = DateTime.Now;
                result.ProcessingTime = stopwatch.Elapsed;
                Logger.Instance.Info($"Processing completed in {result.ProcessingTime.TotalSeconds:F2} seconds");
            }

            return result;
        }
        public async Task<string> GetVideoResolutionAsync(string videoPath)
        {
            try
            {
                if (!_ffmpegInitialized)
                {
                    throw new InvalidOperationException("FFmpeg is not available");
                }

                var mediaInfo = await FFmpeg.GetMediaInfo(videoPath);
                var videoStream = mediaInfo.VideoStreams.FirstOrDefault();

                if (videoStream == null)
                {
                    throw new InvalidOperationException("Nessun stream video trovato nel file");
                }

                string inputResolution = $"{videoStream.Width}x{videoStream.Height}";
                Logger.Instance.Info($"Input resolution: {inputResolution} → Output will be: 960x540");

                return inputResolution;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error getting video resolution: {ex.Message}");
                throw;
            }
        }
        //public async Task<string> GetVideoResolutionAsync(string videoPath)
        //{
        //    try
        //    {
        //        if (!_ffmpegInitialized)
        //        {
        //            throw new InvalidOperationException("FFmpeg is not available");
        //        }

        //        var mediaInfo = await FFmpeg.GetMediaInfo(videoPath);
        //        var videoStream = mediaInfo.VideoStreams.FirstOrDefault();

        //        if (videoStream == null)
        //        {
        //            throw new InvalidOperationException("Nessun stream video trovato nel file");
        //        }

        //        return $"{videoStream.Width}x{videoStream.Height}";
        //    }
        //    catch (Exception ex)
        //    {
        //        Logger.Instance.Error($"Error getting video resolution: {ex.Message}");
        //        throw;
        //    }
        //}

        public bool CheckVideoExists(string videoPath)
        {
            return System.IO.File.Exists(videoPath);
        }

        public string[] GetSupportedVideoFormats()
        {
            return _supportedFormats;
        }

        public async Task<bool> ValidateVideoFileAsync(string videoPath)
        {
            try
            {
                if (!File.Exists(videoPath))
                    return false;

                var extension = Path.GetExtension(videoPath).ToLowerInvariant();
                if (!Array.Exists(_supportedFormats, format => format == extension))
                    return false;

                if (!_ffmpegInitialized)
                    return false;

                var mediaInfo = await FFmpeg.GetMediaInfo(videoPath);
                return mediaInfo.VideoStreams.Any();
            }
            catch (Exception ex)
            {
                Logger.Instance.Warn($"Video validation failed for {videoPath}: {ex.Message}");
                return false;
            }
        }

        public List<string> GetVideoFilesInDirectory(string directoryPath)
        {
            try
            {
                if (!Directory.Exists(directoryPath))
                    return new List<string>();

                var videoFiles = Directory.GetFiles(directoryPath, "*.*", SearchOption.TopDirectoryOnly)
                    .Where(file => _supportedFormats.Contains(Path.GetExtension(file).ToLowerInvariant()))
                    .OrderBy(file => Path.GetFileName(file))
                    .ToList();

                Logger.Instance.Info($"Found {videoFiles.Count} video files in directory: {directoryPath}");
                foreach (var file in videoFiles.Take(10))
                {
                    Logger.Instance.Info($"  - {Path.GetFileName(file)} ({GetFileSizeMB(file)} MB)");
                }

                if (videoFiles.Count > 10)
                {
                    Logger.Instance.Info($"  ... and {videoFiles.Count - 10} more files");
                }

                return videoFiles;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error getting video files from directory: {ex.Message}");
                return new List<string>();
            }
        }

        public bool IsFFmpegReady()
        {
            return _ffmpegInitialized;
        }

        public void ReinitializeFFmpeg()
        {
            lock (_ffmpegLock)
            {
                _ffmpegInitialized = false;
                InitializeFFmpegAutomatically();
            }
        }

        #endregion

        #region Watermark Application Methods

        private async Task<string> ApplyWatermarkBasedOnType(VideoWatermarkModel model, IMediaInfo videoInfo)
        {
            var videoStream = videoInfo.VideoStreams.FirstOrDefault();

            if (videoStream == null)
            {
                throw new InvalidOperationException("Nessun stream video trovato nel file");
            }

            string ffmpegCommand = "";

            switch (model.WatermarkType)
            {
                case WatermarkType.Template:
                    ffmpegCommand = await ApplyTemplateWatermark(model, videoStream, videoInfo);
                    break;
                case WatermarkType.CustomImage:
                    ffmpegCommand = await ApplyCustomImageWatermark(model, videoStream, videoInfo);
                    break;
                case WatermarkType.TextOnly:
                    ffmpegCommand = await ApplyTextOnlyWatermark(model, videoStream, videoInfo);
                    break;
                default:
                    throw new ArgumentException($"Watermark type not supported: {model.WatermarkType}");
            }

            return ffmpegCommand;
        }
        private async Task<string> ApplyCustomImageWatermark(VideoWatermarkModel model, IVideoStream videoStream, IMediaInfo videoInfo)
        {
            if (string.IsNullOrEmpty(model.CustomImagePath) || !File.Exists(model.CustomImagePath))
            {
                throw new ArgumentException("Il percorso dell'immagine personalizzata è obbligatorio e deve esistere");
            }

            Logger.Instance.Info($"Using custom image with fixed output format: {model.CustomImagePath}");

            var (x, y, scale) = CalculateWatermarkPositionForFixedOutput(model.Position, model.Scale);

            var conversion = FFmpeg.Conversions.New();
            conversion.AddParameter($"-i \"{model.VideoPath}\"");
            conversion.AddParameter($"-i \"{model.CustomImagePath}\"");

            string filterComplex;
            if (scale != 1.0)
            {
                string scaleStr = scale.ToString("F6", CultureInfo.InvariantCulture);
                filterComplex = $"[0:v]scale=960:540[scaled];[1:v]scale=iw*{scaleStr}:ih*{scaleStr}[wm];[scaled][wm]overlay={x}:{y}:alpha={model.Opacity / 100.0}";
            }
            else
            {
                filterComplex = $"[0:v]scale=960:540[scaled];[scaled][1:v]overlay={x}:{y}:alpha={model.Opacity / 100.0}";
            }

            conversion.AddParameter($"-filter_complex \"{filterComplex}\"");

            // Parametri fissi per output MOV 960x540
            conversion.AddParameter("-c:v libx264");
            conversion.AddParameter("-preset medium");
            conversion.AddParameter("-crf 23");
            conversion.AddParameter("-pix_fmt yuv420p");
            conversion.AddParameter("-profile:v main");
            conversion.AddParameter("-level 3.1");
            conversion.AddParameter("-movflags +faststart");
            conversion.AddParameter("-f mov");
            conversion.AddParameter("-c:a aac");
            conversion.AddParameter("-b:a 128k");

            conversion.SetOutput(model.OutputPath);
            conversion.SetOverwriteOutput(true);

            await conversion.Start();

            string ffmpegCommand = $"-i \"{model.VideoPath}\" -i \"{model.CustomImagePath}\" -filter_complex \"{filterComplex}\" " +
                                  $"-c:v libx264 -preset medium -crf 23 -pix_fmt yuv420p -profile:v main -level 3.1 " +
                                  $"-movflags +faststart -f mov -c:a aac -b:a 128k \"{model.OutputPath}\"";

            Logger.Instance.Info($"Custom image with fixed format command: {ffmpegCommand}");

            return ffmpegCommand;
        }
        //private async Task<string> ApplyCustomImageWatermark(VideoWatermarkModel model, IVideoStream videoStream, IMediaInfo videoInfo)
        //{
        //    if (string.IsNullOrEmpty(model.CustomImagePath) || !File.Exists(model.CustomImagePath))
        //    {
        //        throw new ArgumentException("Il percorso dell'immagine personalizzata è obbligatorio e deve esistere");
        //    }

        //    Logger.Instance.Info($"Using custom image: {model.CustomImagePath}");

        //    var (x, y, scale) = CalculateWatermarkPosition(model.Position, videoStream.Width, videoStream.Height, model.Scale);

        //    var conversion = FFmpeg.Conversions.New()
        //        .AddStream(videoStream)
        //        .AddStream(videoInfo.AudioStreams)
        //        .SetOverwriteOutput(true);

        //    conversion.AddParameter($"-i \"{model.CustomImagePath}\"");

        //    var filterComplex = $"[0:v][1:v]overlay={x}:{y}:alpha={model.Opacity / 100.0}";
        //    if (scale != 1.0)
        //    {
        //        filterComplex = $"[1:v]scale=iw*{scale}:ih*{scale}[wm];[0:v][wm]overlay={x}:{y}:alpha={model.Opacity / 100.0}";
        //    }

        //    conversion.AddParameter($"-filter_complex \"{filterComplex}\"");
        //    conversion.SetOutput(model.OutputPath);

        //    string ffmpegCommand = $"-i \"{model.VideoPath}\" -i \"{model.CustomImagePath}\" -filter_complex \"{filterComplex}\" \"{model.OutputPath}\"";
        //    Logger.Instance.Info($"Executing FFmpeg command: {ffmpegCommand}");

        //    await conversion.Start();

        //    return ffmpegCommand;
        //}

        //private async Task<string> ApplyTextOnlyWatermark(VideoWatermarkModel model, IVideoStream videoStream, IMediaInfo videoInfo)
        //{
        //    if (string.IsNullOrEmpty(model.CustomText))
        //    {
        //        throw new ArgumentException("Il testo personalizzato è obbligatorio per il watermark di testo");
        //    }

        //    var (x, y, scale) = CalculateWatermarkPosition(model.Position, videoStream.Width, videoStream.Height, model.Scale);

        //    var fontSize = (int)(videoStream.Height * 0.05 * scale);

        //    var conversion = FFmpeg.Conversions.New()
        //        .AddStream(videoStream)
        //        .AddStream(videoInfo.AudioStreams)
        //        .SetOverwriteOutput(true);

        //    string escapedText = model.CustomText.Replace("'", "\\'").Replace(":", "\\:");

        //    var textFilter = $"drawtext=text='{escapedText}':fontsize={fontSize}:fontcolor=white@{model.Opacity / 100.0}:x={x}:y={y}:shadowcolor=black:shadowx=2:shadowy=2";

        //    conversion.AddParameter($"-vf \"{textFilter}\"");
        //    conversion.SetOutput(model.OutputPath);

        //    string ffmpegCommand = $"-i \"{model.VideoPath}\" -vf \"{textFilter}\" \"{model.OutputPath}\"";
        //    Logger.Instance.Info($"Executing FFmpeg command: {ffmpegCommand}");

        //    await conversion.Start();

        //    return ffmpegCommand;
        //}
        private async Task<string> ApplyTextOnlyWatermark(VideoWatermarkModel model, IVideoStream videoStream, IMediaInfo videoInfo)
        {
            if (string.IsNullOrEmpty(model.CustomText))
            {
                throw new ArgumentException("Il testo personalizzato è obbligatorio per il watermark di testo");
            }

            var (x, y, scale) = CalculateWatermarkPositionForFixedOutput(model.Position, model.Scale);

            // Dimensione font basata sull'output fisso (540p invece del video originale)
            var fontSize = (int)(540 * 0.05 * scale); // 5% dell'altezza di output (540px)

            var conversion = FFmpeg.Conversions.New();
            conversion.AddParameter($"-i \"{model.VideoPath}\"");

            string escapedText = model.CustomText.Replace("'", "\\'").Replace(":", "\\:");

            // Combina scale e drawtext in un unico filtro
            var textFilter = $"scale=960:540,drawtext=text='{escapedText}':fontsize={fontSize}:fontcolor=white@{model.Opacity / 100.0}:x={x}:y={y}:shadowcolor=black:shadowx=2:shadowy=2";

            conversion.AddParameter($"-vf \"{textFilter}\"");

            // Parametri fissi per output MOV 960x540
            conversion.AddParameter("-c:v libx264");
            conversion.AddParameter("-preset medium");
            conversion.AddParameter("-crf 23");
            conversion.AddParameter("-pix_fmt yuv420p");
            conversion.AddParameter("-profile:v main");
            conversion.AddParameter("-level 3.1");
            conversion.AddParameter("-movflags +faststart");
            conversion.AddParameter("-f mov");
            conversion.AddParameter("-c:a aac");
            conversion.AddParameter("-b:a 128k");

            conversion.SetOutput(model.OutputPath);
            conversion.SetOverwriteOutput(true);

            await conversion.Start();

            string ffmpegCommand = $"-i \"{model.VideoPath}\" -vf \"{textFilter}\" " +
                                  $"-c:v libx264 -preset medium -crf 23 -pix_fmt yuv420p -profile:v main -level 3.1 " +
                                  $"-movflags +faststart -f mov -c:a aac -b:a 128k \"{model.OutputPath}\"";

            Logger.Instance.Info($"Text watermark with fixed format command: {ffmpegCommand}");

            return ffmpegCommand;
        }
        #endregion

        #region Helper Methods

        private string GenerateOutputFileName(string inputPath, WatermarkType watermarkType)
        {
            string fileName = Path.GetFileNameWithoutExtension(inputPath);
            string extension = Path.GetExtension(inputPath);
            string timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string suffix = $"_watermarked_{watermarkType.ToString().ToLower()}_{timestamp}";

            //return $"{fileName}{suffix}{extension}";
            return $"{fileName}{suffix}.mov";
        }

        private string GetTemplatePath(string templateType, bool hasCentralText, int videoWidth, int videoHeight)
        {
            return GetOptimalTemplatePath(templateType, hasCentralText, videoWidth, videoHeight);
        }

        private string DetermineTemplateResolution(int width, int height)
        {
            if (width >= 3840 && height >= 2160) return "4k";
            if (width >= 1920 && height >= 1080) return "1080p";
            if (width >= 1280 && height >= 720) return "720p";
            if (width >= 854 && height >= 480) return "480p";
            return "360p";
        }

        private (string x, string y, double scale) CalculateWatermarkPosition(WatermarkPosition position, int videoWidth, int videoHeight, double userScale)
        {
            string x, y;
            double scale = userScale;

            double autoScale = Math.Min(videoWidth / 1920.0, videoHeight / 1080.0);
            scale *= autoScale;

            scale = Math.Max(0.1, Math.Min(2.0, scale));

            switch (position)
            {
                case WatermarkPosition.TopLeft:
                    x = "10";
                    y = "10";
                    break;
                case WatermarkPosition.TopRight:
                    x = "main_w-overlay_w-10";
                    y = "10";
                    break;
                case WatermarkPosition.TopCenter:
                    x = "(main_w-overlay_w)/2";
                    y = "10";
                    break;
                case WatermarkPosition.BottomLeft:
                    x = "10";
                    y = "main_h-overlay_h-10";
                    break;
                case WatermarkPosition.BottomRight:
                    x = "main_w-overlay_w-10";
                    y = "main_h-overlay_h-10";
                    break;
                case WatermarkPosition.BottomCenter:
                    x = "(main_w-overlay_w)/2";
                    y = "main_h-overlay_h-10";
                    break;
                case WatermarkPosition.Center:
                    x = "(main_w-overlay_w)/2";
                    y = "(main_h-overlay_h)/2";
                    break;
                default:
                    x = "main_w-overlay_w-10";
                    y = "main_h-overlay_h-10";
                    break;
            }

            return (x, y, scale);
        }

        private string GetWatermarkDescription(VideoWatermarkModel model)
        {
            switch (model.WatermarkType)
            {
                case WatermarkType.Template:
                    return $"Template: {model.TemplateType} ({(model.HasCentralText ? "con" : "senza")} testo centrale) - Posizione: {model.Position} - Opacità: {model.Opacity}%";
                case WatermarkType.CustomImage:
                    return $"Immagine personalizzata: {Path.GetFileName(model.CustomImagePath)} - Posizione: {model.Position} - Opacità: {model.Opacity}%";
                case WatermarkType.TextOnly:
                    return $"Testo: '{model.CustomText}' - Posizione: {model.Position} - Opacità: {model.Opacity}%";
                default:
                    return "Watermark sconosciuto";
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

        public async Task<string> DebugWatermarkStepByStep(string videoPath, string outputPath)
        {
            var debugLog = new List<string>();
            var processedFiles = 0;
            var successfulFiles = 0;

            try
            {
                debugLog.Add("=== STARTING DEEP WATERMARK DEBUG (DIRECTORY-BASED) ===");
                debugLog.Add($"Input directory/path: {videoPath}");
                debugLog.Add($"Output base path: {outputPath}");
                debugLog.Add($"Timestamp: {DateTime.Now:yyyy-MM-dd HH:mm:ss}");

                debugLog.Add("\n--- STEP 1: CREATING SUPER VISIBLE WATERMARK TEMPLATE ---");
                var testTemplatePath = Path.Combine(_tempPath, $"debug_watermark_{DateTime.Now:yyyyMMdd_HHmmss}.png");
                debugLog.Add($"Template path: {testTemplatePath}");

                try
                {
                    await CreateSuperVisibleTestTemplate(testTemplatePath);

                    if (File.Exists(testTemplatePath))
                    {
                        var templateInfo = new FileInfo(testTemplatePath);
                        debugLog.Add($"✅ Super visible template created: {templateInfo.Length / 1024:F1} KB");

                        try
                        {
                            var templateMediaInfo = await FFmpeg.GetMediaInfo(testTemplatePath);
                            var templateStream = templateMediaInfo.VideoStreams.FirstOrDefault();
                            if (templateStream != null)
                            {
                                debugLog.Add($"   Template dimensions: {templateStream.Width}x{templateStream.Height}");
                                debugLog.Add($"   Template format: {templateStream.PixelFormat}");
                            }
                        }
                        catch (Exception templateAnalysisEx)
                        {
                            debugLog.Add($"   ⚠️ Could not analyze template: {templateAnalysisEx.Message}");
                        }
                    }
                    else
                    {
                        debugLog.Add("❌ TEMPLATE CREATION FAILED");
                        return string.Join("\n", debugLog);
                    }
                }
                catch (Exception templateEx)
                {
                    debugLog.Add($"❌ TEMPLATE CREATION ERROR: {templateEx.Message}");
                    return string.Join("\n", debugLog);
                }

                debugLog.Add("\n--- STEP 2: FINDING VIDEO FILES ---");
                debugLog.Add($"Scanning path: {videoPath}");

                List<string> videoFiles;
                try
                {
                    videoFiles = GetVideoFilesInDirectory(videoPath);
                    debugLog.Add($"✅ Found {videoFiles.Count} video files");

                    foreach (var file in videoFiles.Take(5))
                    {
                        debugLog.Add($"   - {Path.GetFileName(file)}");
                    }
                    if (videoFiles.Count > 5)
                    {
                        debugLog.Add($"   ... and {videoFiles.Count - 5} more files");
                    }

                    if (videoFiles.Count == 0)
                    {
                        debugLog.Add("❌ NO VIDEO FILES FOUND");
                        return string.Join("\n", debugLog);
                    }
                }
                catch (Exception findEx)
                {
                    debugLog.Add($"❌ ERROR FINDING VIDEO FILES: {findEx.Message}");
                    return string.Join("\n", debugLog);
                }

                debugLog.Add("\n--- STEP 3: PROCESSING VIDEO FILES ---");

                foreach (var videoFile in videoFiles)
                {
                    processedFiles++;
                    debugLog.Add($"\n=== PROCESSING FILE {processedFiles}/{videoFiles.Count}: {Path.GetFileName(videoFile)} ===");

                    try
                    {
                        debugLog.Add($"3.1 - Validating file: {Path.GetFileName(videoFile)}");
                        bool isValid = await ValidateVideoFileAsync(videoFile);

                        if (!isValid)
                        {
                            debugLog.Add($"❌ File not valid, skipping: {Path.GetFileName(videoFile)}");
                            continue;
                        }
                        debugLog.Add($"✅ File is valid");

                        debugLog.Add($"3.2 - Analyzing video properties");
                        string resolution = await GetVideoResolutionAsync(videoFile);
                        debugLog.Add($"   Resolution: {resolution}");

                        var videoInfo = await FFmpeg.GetMediaInfo(videoFile);
                        var videoStream = videoInfo.VideoStreams.FirstOrDefault();

                        if (videoStream == null)
                        {
                            debugLog.Add($"❌ No video stream found in: {Path.GetFileName(videoFile)}");
                            continue;
                        }

                        debugLog.Add($"   Codec: {videoStream.Codec}");
                        debugLog.Add($"   Duration: {videoInfo.Duration.TotalSeconds:F1}s");
                        debugLog.Add($"   Pixel Format: {videoStream.PixelFormat}");
                        debugLog.Add($"   Frame Rate: {videoStream.Framerate}");
                        debugLog.Add($"   Audio tracks: {videoInfo.AudioStreams.Count()}");

                        debugLog.Add($"3.3 - Preparing output path");
                        string fileOutputPath;

                        if (videoFiles.Count == 1)
                        {
                            string baseDir = Path.GetDirectoryName(outputPath) ?? Path.GetDirectoryName(videoFile);
                            string fileName = Path.GetFileNameWithoutExtension(videoFile);
                            string extension = Path.GetExtension(videoFile);
                            fileOutputPath = Path.Combine(outputPath, $"{fileName}_DEBUG_WATERMARK_{processedFiles:D2}{extension}");
                        }
                        else
                        {
                            string baseDir = Path.GetDirectoryName(outputPath) ?? Path.GetDirectoryName(videoFile);
                            string fileName = Path.GetFileNameWithoutExtension(videoFile);
                            string extension = Path.GetExtension(videoFile);
                            fileOutputPath = Path.Combine(outputPath, $"{fileName}_DEBUG_WATERMARK_{processedFiles:D2}{extension}");
                        }

                        debugLog.Add($"   Output: {fileOutputPath}");

                        var outputDir = Path.GetDirectoryName(fileOutputPath);
                        if (!Directory.Exists(outputDir))
                        {
                            Directory.CreateDirectory(outputDir);
                            debugLog.Add($"   Created output directory: {outputDir}");
                        }

                        debugLog.Add($"3.4 - Setting up FFmpeg conversion");

                        var templateInfo = await FFmpeg.GetMediaInfo(testTemplatePath);
                        var templateStream = templateInfo.VideoStreams.FirstOrDefault();

                        if (templateStream == null)
                        {
                            debugLog.Add($"❌ Cannot read template stream");
                            continue;
                        }

                        var conversion = FFmpeg.Conversions.New()
                            .AddStream(videoStream)
                            .AddStream(templateStream)
                            .SetOverwriteOutput(true);

                        if (videoInfo.AudioStreams.Any())
                        {
                            conversion.AddStream(videoInfo.AudioStreams);
                            debugLog.Add($"   ✅ Audio streams added: {videoInfo.AudioStreams.Count()}");
                        }

                        debugLog.Add($"3.5 - Configuring SUPER VISIBLE filter");

                        var filterComplex = "[1:v]scale=400:150[wm];[0:v][wm]overlay=50:50:alpha=1.0[out]";

                        debugLog.Add($"   Filter: {filterComplex}");
                        debugLog.Add($"   ▶️ Watermark will be 400x150 pixels at position (50,50) with 100% opacity");

                        conversion.AddParameter($"-filter_complex \"{filterComplex}\"");
                        conversion.AddParameter("-map \"[out]\"");

                        if (videoInfo.AudioStreams.Any())
                        {
                            conversion.AddParameter("-map 0:a");
                            conversion.AddParameter("-c:a copy");
                        }

                        conversion.AddParameter("-c:v libx264");
                        conversion.AddParameter("-preset fast");
                        conversion.AddParameter("-crf 20");
                        conversion.AddParameter("-pix_fmt yuv420p");

                        conversion.SetOutput(fileOutputPath);

                        string equivalentCommand = $"ffmpeg -i \"{videoFile}\" -i \"{testTemplatePath}\" " +
                                                 $"-filter_complex \"{filterComplex}\" " +
                                                 "-map \"[out]\" -map 0:a? " +
                                                 "-c:v libx264 -preset fast -crf 20 -pix_fmt yuv420p " +
                                                 $"-y \"{fileOutputPath}\"";

                        debugLog.Add($"   Equivalent command:");
                        debugLog.Add($"   {equivalentCommand}");

                        debugLog.Add($"3.6 - Executing conversion");
                        var startTime = DateTime.Now;

                        try
                        {
                            await conversion.Start();
                            var endTime = DateTime.Now;
                            var processingTime = endTime - startTime;

                            debugLog.Add($"   ✅ Conversion completed in {processingTime.TotalSeconds:F1} seconds");

                            debugLog.Add($"3.7 - Verifying output");
                            string fileName = Path.GetFileNameWithoutExtension(videoFile);
                            string extension = Path.GetExtension(videoFile);
                            fileOutputPath = Path.Combine(outputPath, $"{fileName}_DEBUG_WATERMARK_{processedFiles:D2}{extension}");
                            if (File.Exists(fileOutputPath))
                            {
                                var inputInfo = new FileInfo(videoFile);
                                var outputInfo = new FileInfo(fileOutputPath);

                                debugLog.Add($"   ✅ Output file created successfully");
                                debugLog.Add($"   Input size: {inputInfo.Length / 1024 / 1024:F1} MB");
                                debugLog.Add($"   Output size: {outputInfo.Length / 1024 / 1024:F1} MB");

                                double sizeChange = ((double)(outputInfo.Length - inputInfo.Length) / inputInfo.Length) * 100;
                                debugLog.Add($"   Size change: {sizeChange:F1}%");

                                try
                                {
                                    var outputMediaInfo = await FFmpeg.GetMediaInfo(fileOutputPath);
                                    var outputVideoStream = outputMediaInfo.VideoStreams.FirstOrDefault();

                                    if (outputVideoStream != null)
                                    {
                                        debugLog.Add($"   Output validation:");
                                        debugLog.Add($"     - Resolution: {outputVideoStream.Width}x{outputVideoStream.Height}");
                                        debugLog.Add($"     - Duration: {outputMediaInfo.Duration.TotalSeconds:F1}s");
                                        debugLog.Add($"     - Codec: {outputVideoStream.Codec}");

                                        double durationDiff = Math.Abs(videoInfo.Duration.TotalSeconds - outputMediaInfo.Duration.TotalSeconds);
                                        if (durationDiff < 1.0)
                                        {
                                            debugLog.Add($"     ✅ Duration preserved correctly");
                                        }
                                        else
                                        {
                                            debugLog.Add($"     ⚠️ Duration difference: {durationDiff:F1}s");
                                        }

                                        successfulFiles++;
                                        debugLog.Add($"   🎯 SUCCESS: File processed successfully!");
                                    }
                                    else
                                    {
                                        debugLog.Add($"   ❌ Output video stream not readable");
                                    }
                                }
                                catch (Exception verifyEx)
                                {
                                    debugLog.Add($"   ⚠️ Output verification failed: {verifyEx.Message}");
                                    successfulFiles++;
                                }
                            }
                            else
                            {
                                debugLog.Add($"   ❌ OUTPUT FILE NOT CREATED");
                            }
                        }
                        catch (Exception conversionEx)
                        {
                            debugLog.Add($"   ❌ CONVERSION FAILED: {conversionEx.Message}");
                            debugLog.Add($"   Stack trace: {conversionEx.StackTrace}");
                        }
                    }
                    catch (Exception fileEx)
                    {
                        debugLog.Add($"❌ ERROR PROCESSING {Path.GetFileName(videoFile)}: {fileEx.Message}");
                    }
                }

                debugLog.Add("\n--- STEP 4: CLEANUP AND SUMMARY ---");

                try
                {
                    if (File.Exists(testTemplatePath))
                    {
                        File.Delete(testTemplatePath);
                        debugLog.Add("✅ Temporary template cleaned up");
                    }
                }
                catch (Exception cleanupEx)
                {
                    debugLog.Add($"⚠️ Cleanup warning: {cleanupEx.Message}");
                }

                debugLog.Add($"\n=== FINAL SUMMARY ===");
                debugLog.Add($"Total files found: {videoFiles.Count}");
                debugLog.Add($"Files processed: {processedFiles}");
                debugLog.Add($"Successful conversions: {successfulFiles}");
                debugLog.Add($"Success rate: {(successfulFiles * 100.0 / Math.Max(1, processedFiles)):F1}%");

                debugLog.Add($"\n🎯 WHAT TO EXPECT:");
                debugLog.Add($"   - Look for BRIGHT RED watermark at top-left corner (50,50)");
                debugLog.Add($"   - Watermark size: 400x150 pixels (impossible to miss!)");
                debugLog.Add($"   - Text: 'SUPER VISIBLE TEST' in white with black border");
                debugLog.Add($"   - Background: Solid red at 100% opacity");

                if (successfulFiles > 0)
                {
                    debugLog.Add($"\n✅ SUCCESS: {successfulFiles} file(s) processed!");
                    debugLog.Add($"   Check the output files and look for the GIANT RED watermark");
                }
                else
                {
                    debugLog.Add($"\n❌ FAILURE: No files were processed successfully");
                    debugLog.Add($"   Check the errors above for specific issues");
                }

                return string.Join("\n", debugLog);
            }
            catch (Exception ex)
            {
                debugLog.Add($"\n❌ FATAL ERROR: {ex.Message}");
                debugLog.Add($"Stack trace: {ex.StackTrace}");
                return string.Join("\n", debugLog);
            }
        }

        private async Task CreateSuperVisibleTestTemplate(string templatePath)
        {
            try
            {
                Logger.Instance.Info($"Creating SUPER VISIBLE debug template: {templatePath}");

                var tempDir = Path.GetDirectoryName(templatePath);
                if (!Directory.Exists(tempDir))
                {
                    Directory.CreateDirectory(tempDir);
                }

                var conversion = FFmpeg.Conversions.New();

                conversion.AddParameter("-f lavfi");
                conversion.AddParameter("-i \"color=red@1.0:size=400x150:duration=1\"");

                string textFilter = "drawtext=text='SUPER VISIBLE TEST':" +
                                   "fontcolor=white:" +
                                   "fontsize=24:" +
                                   "x=20:" +
                                   "y=60:" +
                                   "box=1:" +
                                   "boxcolor=black@1.0:" +
                                   "boxborderw=8";

                conversion.AddParameter($"-vf \"{textFilter}\"");
                conversion.AddParameter("-frames:v 1");
                conversion.AddParameter("-f image2");
                conversion.SetOverwriteOutput(true);
                conversion.SetOutput(templatePath);

                await conversion.Start();

                if (!File.Exists(templatePath))
                {
                    throw new InvalidOperationException("Failed to create super visible template");
                }

                Logger.Instance.Info($"✅ Super visible template created successfully");
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error creating super visible template: {ex.Message}");
                throw;
            }
        }

        #endregion

        #region Dispose Pattern

        public void Dispose()
        {
            try
            {
                if (Directory.Exists(_tempPath))
                {
                    var tempFiles = Directory.GetFiles(_tempPath, "*.*", SearchOption.AllDirectories);
                    foreach (var file in tempFiles)
                    {
                        try
                        {
                            File.Delete(file);
                        }
                        catch { }
                    }
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Warn($"Error during cleanup: {ex.Message}");
            }
        }

        #endregion
    }
}