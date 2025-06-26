using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Model
{
    [Table("TipoRisorsa")]
    public class TipoRisorsa
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int IdTipoRisorsa { get; set; }
        public string Description { get; set; }
    }
}
