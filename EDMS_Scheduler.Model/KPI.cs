using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Model
{
    public class KPI
    {
        public int IdPrj { get; set; }
        public string PrjNumber { get; set; }
        public string PrjTitle { get; set; }

        public string Customer { get; set; }
        public decimal DubberAmount { get; set; }
        public decimal DubberEnpalsAmount { get; set; }

        public decimal BookedServicesAmount { get; set; }

        public decimal ForecastServicesAmount { get; set; }

        public bool hasunconfirmed { get; set; }
    }
}
