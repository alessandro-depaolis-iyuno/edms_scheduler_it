using System;
using System.ComponentModel.DataAnnotations;

namespace EDMS_Scheduler.Web.Infrastructure
{
    // Ricostruito da: switch (model.WatermarkType) { case WatermarkType.Template: case WatermarkType.CustomImage: case WatermarkType.TextOnly: }
    public enum WatermarkType
    {
        Template,
        CustomImage,
        TextOnly
    }

    // Ricostruito da: switch (position) { case WatermarkPosition.TopLeft: case WatermarkPosition.TopRight: ... }
    public enum WatermarkPosition
    {
        TopLeft,
        TopRight,
        TopCenter,
        BottomLeft,
        BottomRight,
        BottomCenter,
        Center
    }

    // Ricostruito dalle proprietà usate nel VideoWatermarkService
    public class VideoWatermarkModel
    {
        [Required(ErrorMessage = "Il percorso del video è obbligatorio")]
        [Display(Name = "Percorso Video/Directory")]
        public string VideoPath { get; set; }

        [Required(ErrorMessage = "Il percorso di output è obbligatorio")]
        [Display(Name = "Percorso Output")]
        public string OutputPath { get; set; }

        // Da: model.WatermarkType
        [Display(Name = "Tipo Watermark")]
        public WatermarkType WatermarkType { get; set; } = WatermarkType.Template;

        // Da: model.TemplateType
        [Display(Name = "Tipo Template")]
        public string TemplateType { get; set; } = "depa";

        // Da: model.HasCentralText
        [Display(Name = "Ha Testo Centrale")]
        public bool HasCentralText { get; set; } = false;

        // Da: model.Position
        [Display(Name = "Posizione")]
        public WatermarkPosition Position { get; set; } = WatermarkPosition.BottomRight;

        // Da: model.Opacity
        [Display(Name = "Opacità (%)")]
        [Range(0, 100, ErrorMessage = "L'opacità deve essere tra 0 e 100")]
        public double Opacity { get; set; } = 70;

        // Da: model.Scale
        [Display(Name = "Scala")]
        [Range(0.1, 5.0, ErrorMessage = "La scala deve essere tra 0.1 e 5.0")]
        public double Scale { get; set; } = 1.0;

        // Da: model.CustomText
        [Display(Name = "Testo Personalizzato")]
        public string CustomText { get; set; }

        // Da: model.CustomImagePath
        [Display(Name = "Percorso Immagine Personalizzata")]
        public string CustomImagePath { get; set; }

        // Credenziali di rete (come in AudioController)
        [Display(Name = "Usa Credenziali di Rete")]
        public bool UseNetworkCredentials { get; set; }

        [Display(Name = "Nome Utente")]
        public string NetworkUsername { get; set; }

        [Display(Name = "Password")]
        [DataType(DataType.Password)]
        public string NetworkPassword { get; set; }

        [Display(Name = "Dominio")]
        public string NetworkDomain { get; set; }
    }

    // Ricostruito dalle proprietà usate nel VideoWatermarkService
    //public class VideoWatermarkResult
    //{
    //    // Proprietà esistenti dal service
    //    public string OriginalVideoPath { get; set; }
    //    public string OutputVideoPath { get; set; }
    //    public string FileName { get; set; }
    //    public bool Success { get; set; }
    //    public string ErrorMessage { get; set; }
    //    public System.TimeSpan ProcessingTime { get; set; }
    //    public string VideoResolution { get; set; }
    //    public string WatermarkApplied { get; set; }

    //    // Proprietà aggiuntive per il controller directory
    //    public string InputFilePath { get; set; }
    //    public string InputFileName { get; set; }
    //    public string OutputFilePath { get; set; }
    //    public string OutputFileName { get; set; }
    //    public System.DateTime StartTime { get; set; }
    //    public System.DateTime EndTime { get; set; }
    //    public string FfmpegCommand { get; set; }
    //    public string FfmpegOutput { get; set; }
    //    public string VideoCodec { get; set; }
    //    public string VideoDuration { get; set; }
    //    public string WatermarkType { get; set; }
    //    public string WatermarkPosition { get; set; }

    //    // Compatibilità bidirezionale
    //    public string GetInputPath() => InputFilePath ?? OriginalVideoPath;
    //    public string GetOutputPath() => OutputFilePath ?? OutputVideoPath;
    //    public string GetFileName() => InputFileName ?? FileName;
    //}
    public class VideoWatermarkResult
    {
        // Informazioni base del file
        public string OriginalVideoPath { get; set; }
        public string OutputVideoPath { get; set; }
        public string FileName { get; set; }

        // Nuove proprietà per input/output
        public string InputFilePath { get; set; }
        public string InputFileName { get; set; }
        public string OutputFilePath { get; set; }
        public string OutputFileName { get; set; }

        // Risultato dell'operazione
        public bool Success { get; set; }
        public string ErrorMessage { get; set; }

        // Timing
        public DateTime StartTime { get; set; }
        public DateTime EndTime { get; set; }
        public TimeSpan ProcessingTime { get; set; }

        // Informazioni video
        public string VideoResolution { get; set; }
        public string VideoCodec { get; set; }
        public string VideoDuration { get; set; }

        // Informazioni watermark
        public string WatermarkApplied { get; set; }
        public string WatermarkType { get; set; }
        public string WatermarkPosition { get; set; }

        // 🆕 NUOVE PROPRIETÀ PER LA LOGICA AUTOMATICA
        public bool HasCentralContent { get; set; }     // Risultato del rilevamento automatico
        public string TemplateUsed { get; set; }        // Nome del template utilizzato

        // Informazioni tecniche FFmpeg
        public string FfmpegCommand { get; set; }       // Comando FFmpeg eseguito
        public string FfmpegOutput { get; set; }        // Output/errori di FFmpeg

        // Proprietà di utilità
        public string ProcessingTimeFormatted => ProcessingTime.TotalMinutes > 1
            ? $"{ProcessingTime.TotalMinutes:F1} minuti"
            : $"{ProcessingTime.TotalSeconds:F1} secondi";

        public string FileSizeInfo { get; set; }        // Informazioni sulla dimensione del file

        public string StatusMessage => Success
            ? "Elaborato con successo"
            : $"Errore: {ErrorMessage}";

        // Metodo helper per il log
        public override string ToString()
        {
            return $"VideoWatermarkResult: {FileName} - {(Success ? "SUCCESS" : "FAILED")} in {ProcessingTimeFormatted}";
        }
    }
}