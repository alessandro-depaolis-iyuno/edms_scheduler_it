using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;
using EDMS_Scheduler.Web.Controllers;

namespace EDMS_Scheduler.Web.Models
{
    public class BillingModel
    {
        public string Nome { get; set; }
        public string Cognome { get; set; }
        public string DisplayName { get; set; }
        public string Progetto { get; set; }
        public int IdProgetto { get; set; }
        public int IdRisorsa { get; set; }

        public List<TurnoBillingModel> Turni { get; set; }
        public DateTime DataInizio { get; set; }
        public DateTime DataFine { get; set; }
        public int Nturni { get; set; }

        public string Sala { get; set; }

        public int IdEdms { get; set; }
    }

    public class TurnoBillingModel
    {

        public DateTime inizio { get; set; }
        public DateTime fine { get; set; }
        public int? turno { get; set; }

        
    }
}