using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.IO;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Model
{
    [Table("Timelines")]
    public partial class TimeLine
    {
        public TimeLine()
        {
            TransferDetails = new HashSet<TransferDetails>();
         
        }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idTimeLine { get; set; }
        public int idProgetto { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int idStato { get; set; }
        public int idLaboratorio { get; set; }
        public string Note { get; set; }
        public int? idRisorsa { get; set; }
        public int? idQualityChecker { get; set; }
        public bool Continuous { get; set; }

        public bool Deleted { get; set; }

        public int? IdUser { get; set; }

        public DateTime? DeliverDate { get; set; }
        //public int idClient { get; set; }

        //[ForeignKey("idClient")]
        //public virtual Client Cliente { get; set; }
        private string _director;

        public string Director
        {
            get => _director ?? Progetto?.Director;
            set => _director = value;
        }
        [ForeignKey("idRisorsa")]
        public virtual Risorsa Risorsa { get; set; }

        [ForeignKey("idQualityChecker")]
        public virtual User QualityChecker { get; set; }


        //[ForeignKey("idRisorsa")]
        //public virtual Risorsa Risorsa2 { get; set; }

        [ForeignKey("idLaboratorio")]
        public virtual Laboratorio Laboratorio { get; set; }

        [ForeignKey("idProgetto")]

        public virtual Progetto Progetto { get; set; }
       
        
        [ForeignKey("idStato")]
        public virtual Status Stato { get; set; }


        [ForeignKey("IdUser")]
        public virtual User User { get; set; }

        public virtual ICollection<TransferDetails> TransferDetails { get; set; }

    }
}
