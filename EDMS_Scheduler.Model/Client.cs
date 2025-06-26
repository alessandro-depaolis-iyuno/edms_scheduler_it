using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Model
{
    [Table("Clients") ]
    public partial class Client
    {
        public Client()
        {
            this.Progetti = new HashSet<Progetto>();
        }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idClient { get; set; }
        [StringLength(500)]
        public string DescrizioneCliente { get; set; }

        public virtual ICollection<Progetto> Progetti { get; set; }
    }
}
