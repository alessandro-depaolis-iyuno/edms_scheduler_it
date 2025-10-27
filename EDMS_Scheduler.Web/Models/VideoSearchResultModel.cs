using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class VideoSearchModel
    {
        [Required(ErrorMessage = "Il testo da cercare è obbligatorio")]
        public string Phrase { get; set; }

        [Required(ErrorMessage = "Il percorso della cartella è obbligatorio")]
        public string FolderPath { get; set; }

        public string Language { get; set; } = "it";

        // Estensioni video da cercare (aggiunto supporto QuickTime)
        public string VideoExtensions { get; set; } = ".mp4, .avi, .mov, .mkv, .wmv, .qt, .m4v";

        // Opzione per estrarre solo l'audio
        public bool ExtractAudioOnly { get; set; } = true;

        // Qualità dell'audio estratto
        public string AudioQuality { get; set; } = "medium";

        // Proprietà per le credenziali di rete
        public bool UseNetworkCredentials { get; set; }
        public string NetworkUsername { get; set; }
        public string NetworkPassword { get; set; }
        public string NetworkDomain { get; set; }
    }

    public class VideoSearchResultModel
    {
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public List<VideoOccurrence> Occurrences { get; set; } = new List<VideoOccurrence>();
    }

    public class VideoOccurrence
    {
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Text { get; set; }
        public double Confidence { get; set; }
    }
}