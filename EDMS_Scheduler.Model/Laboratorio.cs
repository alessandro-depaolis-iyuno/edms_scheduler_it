using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Model
{
    [Table("Laboratori")]
    public partial class Laboratorio
    {
        public Laboratorio()
        {
            this.Timelines = new HashSet<TimeLine>();
            this.ChildStudios = new HashSet<Laboratorio>();
        }
        [Key]
        [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        public int idLaboratorio { get; set; }

        public int? IdParent { get; set; }
        [Required]
        public string Descrizione { get; set; }
        public bool isActive { get; set; }
        public int Position { get; set; }
        public virtual ICollection<TimeLine> Timelines { get; set; }
        public bool IsInternal { get; set; }
        public int Floor { get; set; }
    
        public int IdOffice { get; set; }

        // Web.infrastructure.ServiceEnum
        public int? IdService { get; set; }

        [ForeignKey("IdOffice")]
        public virtual Office Office { get; set; }

        [ForeignKey("IdService")]
        public virtual Service Service { get; set; }
        public Laboratorio ParentStudio { get; set; }

        public virtual ICollection<Laboratorio> ChildStudios { get; set; }

    }
}
