using System.Collections.Generic;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class SearchResultModel
    {
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public List<AudioOccurrence> Occurrences { get; set; } = new List<AudioOccurrence>();
    }
}