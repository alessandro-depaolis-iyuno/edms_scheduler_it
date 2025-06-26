using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Models
{
    public class ResourceViewModel
    {

        public int Id { get; set; }
        public string Nominativo
        {
            get;
            set;
        }
        public string Nome { get; set; }
        public string Cognome { get; set; }
        public bool Active { get; set; }

    }
}