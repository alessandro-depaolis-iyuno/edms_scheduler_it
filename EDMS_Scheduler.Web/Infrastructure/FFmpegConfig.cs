using System;
using System.IO;
using System.Web;
using System.Net;
using System.IO.Compression;
using System.Threading.Tasks;
using Xabe.FFmpeg;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public static class FFmpegConfig
    {
        private static bool _initialized = false;
        private static readonly object _lockObject = new object();

        // URL di download per FFmpeg (versione statica per Windows)
        private const string FFMPEG_DOWNLOAD_URL = "https://github.com/BtbN/FFmpeg-Builds/releases/download/latest/ffmpeg-master-latest-win64-gpl.zip";

        public static void EnsureInitialized(HttpServerUtilityBase server)
        {
            if (!_initialized)
            {
                lock (_lockObject)
                {
                    if (!_initialized)
                    {
                        try
                        {
                            string ffmpegDir = HttpContext.Current.Server.MapPath("~/bin/ffmpeg");

                            // Crea la directory se non esiste
                            if (!Directory.Exists(ffmpegDir))
                            {
                                Directory.CreateDirectory(ffmpegDir);
                                Logger.Instance.Info($"Created FFmpeg directory: {ffmpegDir}");
                            }

                            // Verifica se FFmpeg è già presente
                            string ffmpegExe = Path.Combine(ffmpegDir, "ffmpeg.exe");
                            if (!File.Exists(ffmpegExe))
                            {
                                Logger.Instance.Info("FFmpeg not found. Checking system PATH...");

                                // Verifica se FFmpeg è nel PATH di sistema
                                bool ffmpegInPath = CheckIfFFmpegInPath();

                                if (ffmpegInPath)
                                {
                                    Logger.Instance.Info("FFmpeg found in system PATH.");

                                    // Imposta il percorso a null per far usare il PATH di sistema
                                    FFmpeg.SetExecutablesPath(null);
                                    _initialized = true;
                                    return;
                                }
                                else
                                {
                                    Logger.Instance.Info("FFmpeg not found in system PATH. Attempting automatic download...");

                                    try
                                    {
                                        // Scarica FFmpeg automaticamente
                                        bool downloadSuccess = DownloadFFmpeg(ffmpegDir).GetAwaiter().GetResult();

                                        if (downloadSuccess)
                                        {
                                            Logger.Instance.Info($"FFmpeg downloaded and extracted successfully to {ffmpegDir}");
                                        }
                                        else
                                        {
                                            // Se il download fallisce, mostra come installare manualmente
                                            string message = "Impossibile scaricare FFmpeg automaticamente. Per utilizzare questa funzionalità, è necessario:\n" +
                                                            "1. Scaricare FFmpeg da https://ffmpeg.org/download.html\n" +
                                                            "2. Estrarre i file ffmpeg.exe, ffprobe.exe e ffplay.exe\n" +
                                                            $"3. Posizionarli nella cartella {ffmpegDir}\n" +
                                                            "4. Riavviare l'applicazione";

                                            Logger.Instance.Error(message);
                                            throw new FileNotFoundException(message, ffmpegExe);
                                        }
                                    }
                                    catch (Exception ex)
                                    {
                                        Logger.Instance.Error($"Error downloading FFmpeg: {ex.Message}");
                                        throw;
                                    }
                                }
                            }

                            // Verifica di nuovo se FFmpeg esiste (dopo il download)
                            if (!File.Exists(ffmpegExe))
                            {
                                string message = $"FFmpeg.exe non trovato in {ffmpegDir} anche dopo il tentativo di download";
                                Logger.Instance.Error(message);
                                throw new FileNotFoundException(message, ffmpegExe);
                            }

                            // FFmpeg esiste, verifica anche ffprobe
                            string ffprobeExe = Path.Combine(ffmpegDir, "ffprobe.exe");
                            if (!File.Exists(ffprobeExe))
                            {
                                Logger.Instance.Warn($"ffprobe.exe not found in {ffmpegDir}. Some features may not work correctly.");
                            }

                            // Imposta il percorso degli eseguibili
                            FFmpeg.SetExecutablesPath(ffmpegDir);
                            Logger.Instance.Info($"FFmpeg initialized successfully. Path: {ffmpegDir}");
                            _initialized = true;
                        }
                        catch (Exception ex)
                        {
                            Logger.Instance.Error($"Error initializing FFmpeg: {ex.Message}");
                            Logger.Instance.Error($"Stack trace: {ex.StackTrace}");
                            throw new Exception($"Failed to initialize FFmpeg: {ex.Message}", ex);
                        }
                    }
                }
            }
        }

        // Scarica e installa FFmpeg
        private static async Task<bool> DownloadFFmpeg(string destinationFolder)
        {
            Logger.Instance.Info($"Downloading FFmpeg from {FFMPEG_DOWNLOAD_URL}");

            // File temporanei
            string tempZipFile = Path.Combine(Path.GetTempPath(), "ffmpeg_temp.zip");
            string tempExtractFolder = Path.Combine(Path.GetTempPath(), "ffmpeg_extract_" + Guid.NewGuid().ToString());

            try
            {
                // Crea la directory di estrazione temporanea
                if (!Directory.Exists(tempExtractFolder))
                {
                    Directory.CreateDirectory(tempExtractFolder);
                }

                // Scarica il file ZIP
                using (WebClient client = new WebClient())
                {
                    Logger.Instance.Info("Starting download...");
                    await client.DownloadFileTaskAsync(new Uri(FFMPEG_DOWNLOAD_URL), tempZipFile);
                    Logger.Instance.Info($"Download completed to {tempZipFile}");
                }

                // Estrai il file ZIP
                Logger.Instance.Info($"Extracting ZIP to {tempExtractFolder}");
                ZipFile.ExtractToDirectory(tempZipFile, tempExtractFolder);

                // Trova la cartella bin all'interno dell'estrazione (il percorso può variare in base alla build)
                string binFolder = FindBinFolder(tempExtractFolder);

                if (string.IsNullOrEmpty(binFolder))
                {
                    Logger.Instance.Error("Could not find bin folder in FFmpeg extraction");
                    return false;
                }

                // Copia i file necessari nella cartella di destinazione
                Logger.Instance.Info($"Copying FFmpeg executables from {binFolder} to {destinationFolder}");

                CopyFileIfExists(Path.Combine(binFolder, "ffmpeg.exe"), Path.Combine(destinationFolder, "ffmpeg.exe"));
                CopyFileIfExists(Path.Combine(binFolder, "ffprobe.exe"), Path.Combine(destinationFolder, "ffprobe.exe"));
                CopyFileIfExists(Path.Combine(binFolder, "ffplay.exe"), Path.Combine(destinationFolder, "ffplay.exe"));

                return true;
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Error during FFmpeg download and installation: {ex.Message}");
                return false;
            }
            finally
            {
                // Pulizia dei file temporanei
                try
                {
                    if (File.Exists(tempZipFile))
                    {
                        File.Delete(tempZipFile);
                    }

                    if (Directory.Exists(tempExtractFolder))
                    {
                        Directory.Delete(tempExtractFolder, true);
                    }
                }
                catch (Exception ex)
                {
                    Logger.Instance.Warn($"Could not clean up temporary files: {ex.Message}");
                }
            }
        }

        // Trova la cartella bin all'interno dell'archivio estratto
        private static string FindBinFolder(string extractFolder)
        {
            // Controlla se esiste una cartella bin diretta
            string binPath = Path.Combine(extractFolder, "bin");
            if (Directory.Exists(binPath))
            {
                return binPath;
            }

            // Cerca ricorsivamente la cartella bin
            foreach (string dir in Directory.GetDirectories(extractFolder))
            {
                // Cerca in questa cartella
                binPath = Path.Combine(dir, "bin");
                if (Directory.Exists(binPath))
                {
                    return binPath;
                }

                // Se la cartella contiene ffmpeg.exe, è probabilmente la cartella bin
                if (File.Exists(Path.Combine(dir, "ffmpeg.exe")))
                {
                    return dir;
                }

                // Cerca nelle sottocartelle (1 livello)
                foreach (string subdir in Directory.GetDirectories(dir))
                {
                    binPath = Path.Combine(subdir, "bin");
                    if (Directory.Exists(binPath))
                    {
                        return binPath;
                    }

                    if (File.Exists(Path.Combine(subdir, "ffmpeg.exe")))
                    {
                        return subdir;
                    }
                }
            }

            return null;
        }

        // Copia un file se esiste
        private static void CopyFileIfExists(string sourcePath, string destinationPath)
        {
            if (File.Exists(sourcePath))
            {
                File.Copy(sourcePath, destinationPath, true);
                Logger.Instance.Info($"Copied {Path.GetFileName(sourcePath)} to {destinationPath}");
            }
            else
            {
                Logger.Instance.Warn($"Source file not found: {sourcePath}");
            }
        }

        // Verifica se FFmpeg è nel PATH di sistema
        private static bool CheckIfFFmpegInPath()
        {
            try
            {
                using (var process = new System.Diagnostics.Process())
                {
                    process.StartInfo.FileName = "where";  // Comando "where" per Windows, "which" per Linux/Mac
                    process.StartInfo.Arguments = "ffmpeg";
                    process.StartInfo.UseShellExecute = false;
                    process.StartInfo.RedirectStandardOutput = true;
                    process.StartInfo.CreateNoWindow = true;

                    process.Start();
                    string output = process.StandardOutput.ReadToEnd();
                    process.WaitForExit();

                    // Se il comando ha trovato qualcosa, output conterrà il percorso
                    return !string.IsNullOrEmpty(output);
                }
            }
            catch
            {
                return false;  // In caso di errore, assumiamo che FFmpeg non sia disponibile
            }
        }
    }
}