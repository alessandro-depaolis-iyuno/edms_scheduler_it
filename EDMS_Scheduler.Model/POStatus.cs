using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("POStatus")]
    public class POStatus
    {
         [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idPOStatus { get; set; }

         public string Description { get; set; }
    }
}
