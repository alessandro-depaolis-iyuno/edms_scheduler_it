using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("POProjectInfo")]
   public  class POProjectInfo
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdPOProjectInfo { get; set; }

        public int IdProject { get; set; }

        public int IdPurcaseOrder { get; set; }

        public decimal Amount { get; set; }

        public string UoM { get; set; }

        public decimal Qty { get; set; }

        public decimal Unitprice { get; set; }

        [ForeignKey("IdProject")]
        public Progetto Progetto { get; set; }
    }
}
