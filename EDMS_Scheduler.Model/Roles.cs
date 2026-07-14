using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Model
{
    [Table("Ruoli")]
    public partial class Roles
    {
        public Roles()
        {
            this.Utenti = new HashSet<User>();
            isMain = false;
        }

        [Key]
        public int IdRuolo { get; set; }
        [StringLength(100)]
        public string Descrizione { get; set; }
        public string Explanation { get; set; }
        public virtual ICollection<User> Utenti { get; set; }
        public bool isMain { get; set; }

    }
}
