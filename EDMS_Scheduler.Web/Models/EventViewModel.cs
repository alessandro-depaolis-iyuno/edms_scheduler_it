using EDMS_Scheduler.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Drawing;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class EventViewModel
    {
        public int id { get; set; }
        public DateTime? datastart { get; set; }
        public DateTime? dataend { get; set; }
        public int? hhstart { get; set; }
        public int? mmstart { get; set; }
        public int? hhend { get; set; }
        public int? mmend { get; set; }
        public string Testo { get; set; }

        public string datastart_str { get; set; }
        public string dataend_str { get; set; }
        public int Resource { get; set; }
        public int? idRisorsa { get; set; }
        public string Risorsa { get; set; }

        public int? idRisorsa2 { get; set; }

        public int? idQualityChecker { get; set; }
        public string QualityChecker { get; set; }
        public string Risorsa2 { get; set; }
        public string color { get; set; }
        public string Committente { get; set; }
        public string Direttore { get; set; }
        
        public string Titolo { get; set; }
        public string DescrizioneCliente { get; set; }
        public bool continuous { get; set; }

        public int? IdClient { get; set; }
        public int? iddirector { get; set; }
        [Required]
        
        public int Stato { get; set; }
        [Required]
        public int idProgetto { get; set; }
        [StringLength(250)]
        public string Note { get; set; }
        [Required]
        public string Progetto { get; set; }
        public Color? coloreHtml { get; set; }
        public string DeliveryDate { get; set; }
        public string DeliveryDateYMD { get; set; }
        public string delday { get; set; }
        public string delmonth { get; set; }
        public string delyear { get; set; }

        public bool deleted { get; set; }
        public List<TransferDetails> TransferDetails { get; set; }
        public List<TransferDetailsVM> TransferDetailsVMs { get; set; }

        //public List<TransferDetails> TransferDetails { get; set; }
    }

    public class TransferDetailsVM
    {
        public string Episode {  get; set; }
        public string Status {  get; set; }
                         
    }
}