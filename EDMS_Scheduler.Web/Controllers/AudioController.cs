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
using System.Web.Services.Description;
using Microsoft.CognitiveServices.Speech;
using Microsoft.CognitiveServices.Speech.Audio;
using NAudio.Wave;
using System.Text.RegularExpressions;
using EDMS_Scheduler.Web.Infrastructure;
using System.Net.Http;
using System.Net;

namespace EDMS_Scheduler.Web.Controllers
{
    public class AudioController : Controller
    {

        private IAudioSearchService _audioSearchService;
        private static bool _modelInitialized = false;
        private static readonly object _lockObject = new object();
        private static readonly string modelsDirectory = "ggml-medium.bin";//"ggml-large-v3-turbo-q8_0.bin";
        //         string whisperModelPath = Path.Combine(modelsDirectory, "ggml-medium.bin");

        private string modelbin = "ggml-medium.bin";// "ggml-large-v3-turbo-q8_0.bin";
        public AudioController()
        {

            
        }
        private void InitializeServiceIfNeeded()
        {
            Logger.Instance.Info("=== InitializeServiceIfNeeded AUDIO SERVICE ===");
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

                    string whisperModelPath = Path.Combine(modelsDirectory, modelbin);
                    Logger.Instance.Info($"Whisper model path: {whisperModelPath}");

                    // Verifica che il file del modello esista
                    if (System.IO.File.Exists(whisperModelPath))
                    {
                        Logger.Instance.Info("Model file exists");

                        // Verifica la dimensione del file
                        var fileInfo = new FileInfo(whisperModelPath);
                        Logger.Instance.Info($"Model file size: {fileInfo.Length / 1024 / 1024} MB");

                        // Verifica i permessi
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

                    // Prova con il percorso di fallback
                    Logger.Instance.Info("Trying fallback path");

                    try
                    {
                        string fallbackPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", modelsDirectory);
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
        // Metodo di inizializzazione lazy che verrà chiamato nei metodi action quando Server è disponibile
        //private void OLDInitializeServiceIfNeeded()
        //{
        //    if (_audioSearchService == null)
        //    {
        //        try
        //        {
        //            string modelsDirectory = Server.MapPath("~/Models");

        //            if (!Directory.Exists(modelsDirectory))
        //            {
        //                Directory.CreateDirectory(modelsDirectory);
        //            }
        //            //ggml-large-v3-turbo-q8_0.bin
        //            string whisperModelPath = Path.Combine(modelsDirectory,modelbin);
        //            Logger.Instance.Info($"whisperModelPath: {whisperModelPath}");

        //            _audioSearchService = new WhisperAudioSearchService(whisperModelPath);
        //        }
        //        catch (Exception ex)
        //        {
        //            System.Diagnostics.Debug.WriteLine($"Errore nell'inizializzazione: {ex.Message}");
        //            Logger.Instance.Error($"Errore nell'inizializzazione: {ex.Message}");
        //            Logger.Instance.Error($"Errore nell'inizializzazione path: {Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", modelbin)}");
        //            // Fallback a percorso nel bin dell'applicazione
        //            string fallbackPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Models", modelbin);
        //            _audioSearchService = new WhisperAudioSearchService(fallbackPath);
        //        }
        //    }
        //}
        [HttpGet]
        public ActionResult Index()
        {
            InitializeServiceIfNeeded();
            CheckModelStatus();
            return View(new SearchModel());
        }
        [HttpGet]
        public JsonResult CheckModelExists()
        {
            string modelPath = Server.MapPath($"~/Models/{modelbin}");
            bool exists = System.IO.File.Exists(modelPath);
            return Json(new { exists = exists }, JsonRequestBehavior.AllowGet);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<JsonResult> DownloadModel()
        {
            try
            {
                string modelPath = Server.MapPath("~/Models/ggml-base.bin");
                bool success = await _audioSearchService.DownloadModelAsync(modelPath);

                // Crea la directory del modello se non esiste
                string modelDir = Path.GetDirectoryName(modelPath);
                if (!Directory.Exists(modelDir))
                {
                    Directory.CreateDirectory(modelDir);
                }

                // Implementazione del download
                using (var client = new HttpClient())
                {
                    client.Timeout = TimeSpan.FromMinutes(10);
                    string modelUrl = "https://huggingface.co/ggerganov/whisper.cpp/resolve/main/ggml-base.bin";

                    using (var response = await client.GetAsync(modelUrl, HttpCompletionOption.ResponseHeadersRead))
                    {
                        response.EnsureSuccessStatusCode();
                        using (var fileStream = new FileStream(modelPath, FileMode.Create, FileAccess.Write, FileShare.None))
                        {
                            await response.Content.CopyToAsync(fileStream);
                        }
                    }
                }

                return Json(new { success = true });
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Errore nel download del modello: {ex.Message}");
                return Json(new { success = false, errorMessage = ex.Message });
            }
        }
        [HttpGet]
        public ActionResult CheckModelStatus()
        {
            // Controlla una sola volta per sessione
            if (!_modelInitialized)
            {
                lock (_lockObject)
                {
                    if (!_modelInitialized)
                    {
                        string modelPath = Server.MapPath($"~/Models/modelbin");
                        bool modelExists = System.IO.File.Exists(modelPath);
                        ViewBag.ModelExists = modelExists;
                        ViewBag.ModelPath = modelPath;

                        // Segna come inizializzato
                        _modelInitialized = true;

                        // Se il modello non esiste, reindirizza alla pagina di download
                        if (!modelExists)
                        {
                            return View("ModelDownload");
                        }
                    }
                }
            }

            return null; // Continua normalmente se il modello esiste
        }

        //[HttpPost]
        //public async Task<ActionResult> Search(SearchModel model)
        //{
        //    InitializeServiceIfNeeded();
        //    List<SearchResultModel> results = new List<SearchResultModel>();
        //    if (!ModelState.IsValid)
        //    {
        //        return View("Index", model);
        //    }

        //    if (!Directory.Exists(model.FolderPath))
        //    {
        //        ModelState.AddModelError("FolderPath", "La cartella specificata non esiste");
        //        return View("Index", model);
        //    }
        //    try
        //    {
        //        results = await _audioSearchService.SearchPhraseInProToolsFiles(model.FolderPath, model.Phrase, model.Language);

        //        // Salva i risultati in TempData per poterli recuperare nel metodo Results
        //        TempData["SearchResults"] = results;
        //    }
        //    catch (Exception)
        //    {

        //        throw;
        //    }


        //    return View("Results", results);
        //}
        [HttpPost]
        public async Task<ActionResult> Search(SearchModel model)
        {
            Logger.Instance.Info("=== START SEARCH ===");
            Logger.Instance.Info($"FolderPath: {model.FolderPath}");
            Logger.Instance.Info($"Phrase: {model.Phrase}");
            Logger.Instance.Info($"Language: {model.Language}");

            InitializeServiceIfNeeded();

            // Verifica che il servizio sia inizializzato
            if (_audioSearchService == null)
            {
                Logger.Instance.Error("AudioSearchService is NULL after initialization!");
                ModelState.AddModelError("", "Servizio di ricerca non inizializzato correttamente");
                return View("Index", model);
            }

            List<SearchResultModel> results = new List<SearchResultModel>();

            if (!ModelState.IsValid)
            {
                Logger.Instance.Info("ModelState is not valid");
                return View("Index", model);
            }

            try
            {
                Logger.Instance.Info($"Checking if folder exists: {model.FolderPath}");
                Logger.Instance.Info($"UseNetworkCredentials {model.UseNetworkCredentials} - {model.NetworkUsername}");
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
                                results = await _audioSearchService.SearchPhraseInProToolsFiles(model.FolderPath, model.Phrase, model.Language);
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

                    // Lista i file nella cartella per debug
                    try
                    {
                        var files = Directory.GetFiles(model.FolderPath, "*.wav", SearchOption.AllDirectories)
                            .Union(Directory.GetFiles(model.FolderPath, "*.mp3", SearchOption.AllDirectories))
                            .Union(Directory.GetFiles(model.FolderPath, "*.aif", SearchOption.AllDirectories))
                            .Union(Directory.GetFiles(model.FolderPath, "*.aiff", SearchOption.AllDirectories))
                            .ToList();

                        Logger.Instance.Info($"Found {files.Count} audio files in folder");

                        if (files.Count == 0)
                        {
                            Logger.Instance.Error("No audio files found in the specified folder");
                        }
                        else
                        {
                            // Log solo i primi 5 file per debug
                            for (int i = 0; i < Math.Min(5, files.Count); i++)
                            {
                                Logger.Instance.Info($"Audio file {i + 1}: {files[i]}");
                            }
                        }
                    }
                    catch (Exception ex)
                    {
                        Logger.Instance.Error($"Error listing files: {ex.Message}");
                    }
                    Logger.Instance.Info($"from search to SearchPhraseInProToolsFiles {model.FolderPath} {model.Phrase} {model.Language}");

                    results = await _audioSearchService.SearchPhraseInProToolsFiles(model.FolderPath, model.Phrase, model.Language);
                    Logger.Instance.Info($"Search completed. Found {results.Count} results");
                }

                TempData["SearchText"] = model.Phrase;
                TempData["SearchResults"] = results;

                Logger.Instance.Info("=== SEARCH COMPLETED SUCCESSFULLY ===");
                return View("Results", results);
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
        [HttpPost]
        public async Task<ActionResult> OLDSearch(SearchModel model)
        {
            Logger.Instance.Info("Start Search");
            InitializeServiceIfNeeded();
            List<SearchResultModel> results = new List<SearchResultModel>();

            if (!ModelState.IsValid)
            {
                return View("Index", model);
            }

            try
            {
                // Verifica se la cartella esiste o richiede credenziali
                Logger.Instance.Info($"Start FolderPath {model.FolderPath}");
                Logger.Instance.Info($"UseNetworkCredentials {model.UseNetworkCredentials} - {model.NetworkUsername}");
                if (!Directory.Exists(model.FolderPath))
                {
                    // Se sono fornite credenziali, prova ad utilizzarle
                    if (model.UseNetworkCredentials )
                    {
                        try
                        {
                            // Crea credenziali
                            var networkCredential = new NetworkCredential(
                                model.NetworkUsername,
                                model.NetworkPassword,
                                string.IsNullOrEmpty(model.NetworkDomain) ? null : model.NetworkDomain
                            );
                            Logger.Instance.Info($"UseNetworkCredentials {model.NetworkUsername}");

                            // Usa le credenziali
                            using (new NetworkConnection(model.FolderPath, networkCredential))
                            {
                                if (!Directory.Exists(model.FolderPath))
                                {
                                    ModelState.AddModelError("FolderPath", "La cartella specificata non esiste o le credenziali non sono corrette");
                                    return View("Index", model);
                                }

                                // Esegui la ricerca con le credenziali attive
                                results = await _audioSearchService.SearchPhraseInProToolsFiles(model.FolderPath, model.Phrase, model.Language);
                            }
                        }
                        catch (Exception ex)
                        {
                            ModelState.AddModelError("FolderPath", $"Errore nell'accesso alla cartella: {ex.Message}");
                            return View("Index", model);
                        }
                    }
                    else
                    {
                        ModelState.AddModelError("FolderPath", "La cartella specificata non esiste");
                        return View("Index", model);
                    }
                }
                else
                {
                    // La cartella esiste, procedi con la ricerca normale
                    results = await _audioSearchService.SearchPhraseInProToolsFiles(model.FolderPath, model.Phrase, model.Language);
                }
                TempData["SearchText"] = model.Phrase;

                TempData["SearchResults"] = results;
                return View("Results", results);
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Errore durante la ricerca: {ex.Message}");
                //ModelState.AddModelError("", $"Errore durante la ricerca: {ex.Message}");
                return View("Index", model);
            }
        }
        [HttpPost]
        public JsonResult CheckNetworkAccess(string folderPath)
        {
            try
            {
                // Prova ad accedere alla cartella
                if (Directory.Exists(folderPath))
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
                // Altro errore - probabilmente la cartella non esiste
                // Proviamo comunque con le credenziali
                return Json(new { requiresCredentials = true });
            }
        }
        //[HttpGet]
        //public ActionResult PlayAudio(string filePath, int startTimeMs, int endTimeMs)
        //{
        //    InitializeServiceIfNeeded();
        //    if (!System.IO.File.Exists(filePath))
        //    {
        //        return HttpNotFound();
        //    }

        //    // Estrai il segmento audio dal file e invialo come risposta
        //    var audioSegment = _audioSearchService.ExtractAudioSegment(filePath, startTimeMs, endTimeMs);
        //    return File(audioSegment, "audio/wav");
        //}
        [HttpGet]
        public ActionResult PlayAudio(string filePath, int startTimeMs, int endTimeMs)
        {
            InitializeServiceIfNeeded();

            if (!System.IO.File.Exists(filePath))
            {
                return HttpNotFound();
            }

            try
            {
                // Crea un file temporaneo per il segmento WAV
                string tempWavFile = Path.Combine(Path.GetTempPath(), $"segment_{Guid.NewGuid()}.wav");
                string tempMp3File = Path.Combine(Path.GetTempPath(), $"segment_{Guid.NewGuid()}.mp3");

                try
                {
                    // Estrai il segmento audio e salvalo come WAV
                    byte[] audioData = _audioSearchService.ExtractAudioSegment(filePath, startTimeMs, endTimeMs);

                    // Ottieni informazioni sul formato del file originale
                    WaveFormat waveFormat;
                    using (var reader = new MediaFoundationReader(filePath))
                    {
                        waveFormat = reader.WaveFormat;
                    }

                    // Crea un file WAV completo
                    using (var writer = new WaveFileWriter(tempWavFile, waveFormat))
                    {
                        writer.Write(audioData, 0, audioData.Length);
                    }

                    // Converti WAV in MP3 usando NAudio e MediaFoundation
                    using (var reader = new WaveFileReader(tempWavFile))
                    {
                        MediaFoundationEncoder.EncodeToMp3(reader, tempMp3File);
                    }

                    // Leggi il file MP3 in memoria
                    byte[] mp3Data = System.IO.File.ReadAllBytes(tempMp3File);

                    // Impostazione delle intestazioni HTTP
                    Response.AddHeader("Accept-Ranges", "bytes");
                    Response.AddHeader("Content-Disposition", "inline; filename=audio-segment.mp3");

                    // Restituisci il file MP3
                    return File(mp3Data, "audio/mpeg");
                }
                finally
                {
                    // Pulizia dei file temporanei
                    if (System.IO.File.Exists(tempWavFile))
                        System.IO.File.Delete(tempWavFile);

                    if (System.IO.File.Exists(tempMp3File))
                        System.IO.File.Delete(tempMp3File);
                }
            }
            catch (Exception ex)
            {
                Logger.Instance.Error($"Errore durante la riproduzione audio: {ex.Message}");
                return new HttpStatusCodeResult(500, "Errore durante la riproduzione audio");
            }
        }
        [HttpGet]
        public ActionResult Results(string sessionId)
        {
            // Recupera i risultati salvati in TempData
            if (TempData["SearchResults"] != null)
            {
                var results = TempData["SearchResults"] as List<SearchResultModel>;
                return View(results);
            }

            // Se non ci sono risultati, reindirizza alla pagina di ricerca
            return RedirectToAction("Index");
        }
    }
}
 