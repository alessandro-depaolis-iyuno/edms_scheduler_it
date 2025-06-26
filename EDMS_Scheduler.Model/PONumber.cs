using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("PoNumber")]
    public class PONumber
    {
        [Key]
        public int IdPONumber { get; set; }

        public string PO_Number { get; set; }

        public int IntPONumber { get; set; }
        public DateTime CreationDate { get; set; }
        
       
    }
}
