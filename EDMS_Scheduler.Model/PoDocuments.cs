using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("PoDocuments")]
    public class PoDocuments
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdPoDocument { get; set; }
        public int IdPurchaseOrder { get; set; }
        public string FileName { get; set; }
        public byte[] File { get; set; }

        public string Description { get; set; }

        [ForeignKey("IdPurchaseOrder")]
        public virtual PurchaseOrder PurchaseOrder { get; set; }

    }
}
