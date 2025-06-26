using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    [Table("ProjectActivity")]
    public class ProjectActivity
    {

        //[Key]
        //[DatabaseGenerated(DatabaseGeneratedOption.Identity)]
        //public int IdProjectActivity { get; set; }
        public int idProject { get; set; }

        public int idActivity { get; set; }

        [ForeignKey("idProject")]
        public virtual Progetto Project { get; set; }

        [ForeignKey("idActivity")]
        public virtual Activity Activity { get; set; }

        public int NumberOfActivities { get; set; }
        public decimal UnitCost { get; set; }
    }
}
