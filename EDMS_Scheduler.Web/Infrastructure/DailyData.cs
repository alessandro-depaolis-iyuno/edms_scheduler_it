using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class DailyData
    {
        
        public int Id { get; set; }

        public int IdResource { get; set; }
        public string Name { get; set; }
        public string LastName { get; set; }
        public DateTime? Birthdate { get; set; }
        public DateTime From { get; set; }
        public DateTime To { get; set; }

        public int floor { get; set; }

        public string Studio { get; set; }
        public string Facility { get; set; }
        public string Titolo { get; set; }
        public string Ruolo { get; set; }
        public string QRCode { get; set; }

        public bool IsProDub { get; set; }
    }
}