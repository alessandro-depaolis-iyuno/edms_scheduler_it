using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
     [Table("Turni")]
    public class Turni
    {
         [Key]
         [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
         public int idTurno { get; set; }

         public string Descrizione { get; set; }

         public TimeSpan Start { get; set; }

         public TimeSpan Stop { get; set; }

    }
}
