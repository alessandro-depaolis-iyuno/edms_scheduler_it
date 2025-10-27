using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Web.Infrastructure
{
    /// <summary>
    /// Interface per il servizio di applicazione watermark video
    /// Supporta processamento singolo file e batch directory
    /// </summary>
    public interface IVideoWatermarkService : IDisposable
    {
        #region Core Watermark Methods

        /// <summary>
        /// Applica il watermark a un singolo file video
        /// </summary>
        /// <param name="model">Modello con configurazione watermark</param>
        /// <returns>Risultato dell'operazione con dettagli sul processamento</returns>
        Task<VideoWatermarkResult> ApplyWatermarkAsync(VideoWatermarkModel model);

        #endregion

        #region Video Information Methods

        /// <summary>
        /// Ottiene la risoluzione di un file video (es. "1920x1080")
        /// </summary>
        /// <param name="videoPath">Percorso del file video</param>
        /// <returns>Stringa con risoluzione nel formato WIDTHxHEIGHT</returns>
        Task<string> GetVideoResolutionAsync(string videoPath);

        /// <summary>
        /// Verifica se un file video esiste fisicamente
        /// </summary>
        /// <param name="videoPath">Percorso del file video</param>
        /// <returns>True se il file esiste</returns>
        bool CheckVideoExists(string videoPath);

        /// <summary>
        /// Valida se un file è un video supportato e leggibile
        /// </summary>
        /// <param name="videoPath">Percorso del file video</param>
        /// <returns>True se il file è un video valido e supportato</returns>
        Task<bool> ValidateVideoFileAsync(string videoPath);

        /// <summary>
        /// Ottiene l'array dei formati video supportati (es. [".mp4", ".mov", ".avi"])
        /// </summary>
        /// <returns>Array di estensioni supportate</returns>
        string[] GetSupportedVideoFormats();

        #endregion

        #region Directory Processing Methods

        /// <summary>
        /// Ottiene tutti i file video in una directory
        /// </summary>
        /// <param name="directoryPath">Percorso della directory</param>
        /// <returns>Lista dei percorsi completi dei file video trovati</returns>
        List<string> GetVideoFilesInDirectory(string directoryPath);

        #endregion

        #region FFmpeg Management Methods

        /// <summary>
        /// Verifica se FFmpeg è pronto per l'uso
        /// </summary>
        /// <returns>True se FFmpeg è configurato e funzionante</returns>
        bool IsFFmpegReady();

        /// <summary>
        /// Forza la re-inizializzazione di FFmpeg (include download automatico se necessario)
        /// </summary>
        void ReinitializeFFmpeg();

        #endregion

        #region Debug and Testing Methods

        /// <summary>
        /// 🔧 DEBUG: Testa la visibilità dei watermark applicando un watermark di test molto visibile
        /// </summary>
        /// <param name="videoPath">Percorso del video di input per il test</param>
        /// <param name="outputPath">Percorso del video di output del test</param>
        /// <returns>Messaggio di risultato del test</returns>
        Task<string> TestWatermarkVisibility(string videoPath, string outputPath);

        /// <summary>
        /// 🔧 DEBUG: Crea template di test visibili usando Xabe.FFmpeg
        /// </summary>
        /// <returns>Lista dei nomi dei template creati con successo</returns>
        Task<List<string>> CreateTestTemplatesAsync();

        /// <summary>
        /// 🔧 UTILITY: Assicura che i template siano pronti e validi (inizializzazione asincrona completa)
        /// </summary>
        /// <returns>Task completato quando i template sono pronti</returns>
        Task EnsureTemplatesReadyAsync();
        /// <summary>
        /// 🔧 DEBUG: Debug approfondito del processo di watermarking step-by-step
        /// </summary>
        /// <param name="videoPath">Percorso del video di input</param>
        /// <param name="outputPath">Percorso del video di output per il debug</param>
        /// <returns>Log dettagliato di ogni step del processo</returns>
        Task<string> DebugWatermarkStepByStep(string videoPath, string outputPath);

        #endregion
    }
}