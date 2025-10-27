using System;

namespace EDMS_Scheduler.Web.Infrastructure
{
    public class AudioOccurrence
    {
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public string Context { get; set; }
        public string Text { get; set; }
        public double Confidence { get; set; }
    }
}