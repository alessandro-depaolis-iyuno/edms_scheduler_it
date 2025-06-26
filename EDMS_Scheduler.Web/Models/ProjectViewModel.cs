using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Linq;
using System.Web;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Web.Models
{
    public class ProjectViewModel
    {
        public ProjectViewModel()
        {
            this.TimeLines = new HashSet<TimeLine>();
            this.ProjectActivities = new HashSet<ProjectActivity>();
        }
         
        public int idProgetto { get; set; }
        [Required(ErrorMessage = "Required")]
        public int idClient { get; set; }


        [StringLength(500)]
        [Required(ErrorMessage = "Required")]
        public string Titolo { get; set; }

        [Required(ErrorMessage = "Required")]
        public string WO_Number { get; set; }

        [Required(ErrorMessage = "Required")]
        public string Director { get; set; }
        public bool IsActive { get; set; }

      
        public virtual Client Cliente { get; set; }


        public virtual ICollection<TimeLine> TimeLines { get; set; }
        public virtual ICollection<ProjectActivity> ProjectActivities { get; set; }
    }
}