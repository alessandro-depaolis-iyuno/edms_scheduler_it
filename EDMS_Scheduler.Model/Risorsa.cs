using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Model
{
    [Table("Risorse")]
    public class Risorsa
    {
        public Risorsa()
        {
            this.Timelines = new HashSet<TimeLine>();
            this.PurchaseOrders = new HashSet<PurchaseOrder>();
            this.PoResourcesbyVendor=new HashSet<POResourcesInfo>();

        }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idRisorsa { get; set; }
        public int? idEdms { get; set; }
        public string Nome { get; set; }
        public string Cognome { get; set; }
        //public int? IdTipoRisorsa { get; set; }
        //public virtual TipoRisorsa Tipo { get; set; }
        public int? IdVendor { get; set; }

        
        public bool Active { get; set; }
        public virtual ICollection<TimeLine> Timelines { get; set; }
        public virtual ICollection<PurchaseOrder> PurchaseOrders { get; set; }

        public virtual ICollection<POResourcesInfo> PoResourcesbyVendor { get; set; }
            [ForeignKey("IdVendor")]
        public virtual Vendor Vendor { get; set; }

    }
}
