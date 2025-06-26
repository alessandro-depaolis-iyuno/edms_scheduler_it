using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.Infrastructure
{
    public interface IHandles<T> where T : IDomainEvent
    {
        void Handle(T args); 
    }
}
