using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("POResources")]
    public class POResources
    {
        public int idPOResources { get; set; }

        public int IdPurchaseOrder { get; set; }


        public int IdResource { get; set; }

        [ForeignKey("IdPurchaseOrder")]
        public virtual PurchaseOrder PurchaseOrder { get; set; }

        [ForeignKey("IdResource")]
        public virtual Risorsa Resource { get; set; }

      
    }
}
