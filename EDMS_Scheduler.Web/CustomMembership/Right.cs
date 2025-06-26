using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Web.CustomMembership
{
    public class Right
    {
        protected Right() { }
        public Right(int rightId, string description)
        {
            RightId = rightId;
            Description = description;
        }

        public virtual int RightId { get; set; }
        public virtual string Description { get; set; }
    }
}
