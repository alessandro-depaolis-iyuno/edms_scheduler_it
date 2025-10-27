using System;
using System.ComponentModel.DataAnnotations;

namespace EDMS_Scheduler.Web.Models
{
    /// <summary>
    /// Modello per la ricerca e selezione di file video in una directory
    /// </summary>
    public class VideoSearchModelOld
    {
        [Required(ErrorMessage = "Il percorso della directory è obbligatorio")]
        [Display(Name = "Directory Video")]
        public string DirectoryPath { get; set; }

        [Display(Name = "Cerca anche nelle sottocartelle")]
        public bool IncludeSubdirectories { get; set; } = false;

        [Display(Name = "Filtro per tipo file")]
        public string FileTypeFilter { get; set; } = "all"; // all, mp4, mov, avi, etc.

        [Display(Name = "Dimensione minima file (MB)")]
        public double? MinFileSizeMB { get; set; }

        [Display(Name = "Dimensione massima file (MB)")]
        public double? MaxFileSizeMB { get; set; }

        // Proprietà per le credenziali di rete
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

    /// <summary>
    /// Modello per i risultati della ricerca video
    /// </summary>
    public class VideoSearchResult
    {
        public string FilePath { get; set; }
        public string FileName { get; set; }
        public string FileExtension { get; set; }
        public long FileSizeBytes { get; set; }
        public string FileSizeFormatted { get; set; }
        public DateTime CreationDate { get; set; }
        public DateTime ModifiedDate { get; set; }
        public string VideoResolution { get; set; }
        public string VideoDuration { get; set; }
        public string VideoCodec { get; set; }
        public bool IsValid { get; set; }
        public string ErrorMessage { get; set; }
    }
}