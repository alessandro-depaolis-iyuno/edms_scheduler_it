using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using System.Web;
using EDMS_Scheduler.Web.Infrastructure;
using EDMS_Scheduler.Web.Models;
using Xabe.FFmpeg;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class VideoAudioService : IVideoAudioService
    {
        private readonly string[] _videoExtensions = { ".mp4", ".avi", ".mov", ".mkv", ".wmv", ".flv" };
        private readonly string _ffmpegPath;
        private static bool _ffmpegInitialized = false;
        private static readonly object _ffmpegLock = new object();
        public VideoAudioService() {
            _ffmpegPath = HttpContext.Current.Server.MapPath("~/bin/FFmpeg");
            InitializeServiceBasic();
        }
        private void InitializeServiceBasic()
        {
             
            InitializeFFmpegAutomatically();
            
        }
        private void InitializeFFmpegAutomatically()
        {
            Logger.Instance.Info("InitializeFFmpegAutomatically");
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
        public async Task<List<VideoFileInfo>> GetVideoFilesAsync(string folderPath)
        {
            var videoFiles = new List<VideoFileInfo>();

            if (!Directory.Exists(folderPath))
                return videoFiles;

            var files = Directory.GetFiles(folderPath)
                .Where(f => _videoExtensions.Contains(Path.GetExtension(f).ToLower()))
                .ToList();

            foreach (var file in files)
            {
                var fileInfo = new FileInfo(file);
                var mediaInfo = await FFmpeg.GetMediaInfo(file);

                videoFiles.Add(new VideoFileInfo
                {
                    FileName = Path.GetFileName(file),
                    FilePath = file,
                    FileSize = fileInfo.Length,
                    Duration = mediaInfo.Duration,
                    IsSelected = true
                });
            }

            return videoFiles;
        }

        public async Task<AudioExtractionResult> ExtractAudioAsync(string videoPath, string outputFolder)
        {
            var result = new AudioExtractionResult
            {
                SourceVideoPath = videoPath,
                ProcessedAt = DateTime.Now
            };

            var startTime = DateTime.Now;

            try
            {
                var outputFileName = Path.GetFileNameWithoutExtension(videoPath) + ".wav";
                var outputPath = Path.Combine(outputFolder, outputFileName);

                // Crea la cartella di output se non esiste
                Directory.CreateDirectory(outputFolder);

                var mediaInfo = await FFmpeg.GetMediaInfo(videoPath);
                var audioStream = mediaInfo.AudioStreams.FirstOrDefault();

                if (audioStream == null)
                {
                    result.Success = false;
                    result.ErrorMessage = "Nessuno stream audio trovato nel video";
                    return result;
                }

                //var conversion = FFmpeg.Conversions.New()
                //    .AddStream(audioStream)
                //    .SetOutput(outputPath)
                //    .SetAudioCodec(AudioCodec.pcm_s16le) // WAV format
                //    .SetAudioSamplingRate(16000) // Ottimale per Whisper
                //    .SetAudioBitrate(128);
                var conversion = FFmpeg.Conversions.New()
                    .AddStream(audioStream)
                    .SetOutput(outputPath)
                    .AddParameter("-acodec pcm_s16le") // Codec WAV
                    .AddParameter("-ar 16000"); // Sample rate
                await conversion.Start();

                result.OutputAudioPath = outputPath;
                result.Success = true;
                result.ProcessingTime = DateTime.Now - startTime;
            }
            catch (Exception ex)
            {
                result.Success = false;
                result.ErrorMessage = ex.Message;
                result.ProcessingTime = DateTime.Now - startTime;
            }

            return result;
        }

        public async Task<List<AudioExtractionResult>> ExtractAudioBatchAsync(List<string> videoPaths, string outputFolder, IProgress<int> progress = null)
        {
            var results = new List<AudioExtractionResult>();
            var totalFiles = videoPaths.Count;
            var processed = 0;

            foreach (var videoPath in videoPaths)
            {
                var result = await ExtractAudioAsync(videoPath, outputFolder);
                results.Add(result);

                processed++;
                progress?.Report((processed * 100) / totalFiles);
            }

            return results;
        }
    }
}