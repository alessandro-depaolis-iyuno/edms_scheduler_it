using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure.DataTableDTO
{
    public class BookingDTO
    {
       
            public string Facility { get; set; }
            public int IdPrj { get; set; }
            public string Title { get; set; }
            public string NavNumber { get; set; }
            public decimal? EstimatedDialog { get; set; }
            public decimal? EstimatedVocal { get; set; }
            public int? Booked { get; set; }
            public int? TotalHoursDialog { get; set; }
            public int? TotalHoursVocal { get; set; }
        
            public string Office { get; set; }
           // public int NLines { get; set; }

            public int NLines { get; set; }
            public List<string> user { get; set; }
        
    }
}