using System;
using System.Collections.Generic;
using System.Linq;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class SearchModel
    {
        public string Phrase { get; set; }
        public string FolderPath { get; set; }
        public string Language { get; set; } = "it";

        // Proprietà per le credenziali di rete
        public bool UseNetworkCredentials { get; set; }
        public string NetworkUsername { get; set; }
        public string NetworkPassword { get; set; }
        public string NetworkDomain { get; set; }
    }
}