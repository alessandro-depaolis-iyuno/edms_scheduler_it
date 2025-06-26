using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Model
{
    [Table("Stati")]
    public partial class Status
    {
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idStato { get; set; }
        public string Descrizione { get; set; }
        public string Colore { get; set; }

    }
}
