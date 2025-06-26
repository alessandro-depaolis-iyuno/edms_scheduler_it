using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class PrjViewModel
    {
        public int Id { get; set; }
        public string Titolo { get; set; }
        public string Ciente { get; set; }
        public string Laboratorio { get; set; }
        public string WO_Number { get; set; }
        public string Director { get; set; }
        public bool Active { get; set; }

        public bool IsClosed { get; set; }

        public DateTime StartDate { get; set; }
        public DateTime EndDate { get; set; }

        public DateTime? CreationDate { get; set; }

        public string UserCreation { get; set; }

        public string Office { get; set; }
    }
}