using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("POResourcesInfo")]
    public class POResourcesInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdPOResourcesInfo { get; set; }

        public int IdResource { get; set; }

        public int IdPurcaseOrder { get; set; }

        public decimal Amount { get; set; }

        [ForeignKey("IdResource")]
        public Risorsa Risorsa { get; set; }


    }
}
