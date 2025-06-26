using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("WOFromEDMS")]
   public  class WorkOrderFromEDMS
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idWOFromEDMS { get; set; }
        public int idProgetto { get; set; }
        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }
        public int? idStato { get; set; }
        public int? idLaboratorio { get; set; }
        public string Note { get; set; }
        public int? idRisorsa { get; set; }
        public bool Continuous { get; set; }

        
        public bool Deleted { get; set; }

        public int? IdUser { get; set; }
        //public int idClient { get; set; }

        //[ForeignKey("idClient")]
        //public virtual Client Cliente { get; set; }

        [ForeignKey("idRisorsa")]
        public virtual Risorsa Risorsa { get; set; }

        //[ForeignKey("idRisorsa")]
        //public virtual Risorsa Risorsa2 { get; set; }

        [ForeignKey("idLaboratorio")]
        public virtual Laboratorio Laboratorio { get; set; }

        [ForeignKey("idProgetto")]

        public virtual Progetto Progetto { get; set; }


        [ForeignKey("idStato")]
        public virtual Status Stato { get; set; }


        [ForeignKey("IdUser")]
        public virtual User Utente { get; set; }
        
    }
}
