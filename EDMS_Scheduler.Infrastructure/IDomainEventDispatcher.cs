using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Infrastructure
{
    public interface IDomainEventDispatcher
    {
        void Dispatch<TEvent>(TEvent eventToDispatch) where TEvent : IDomainEvent;
        void Dispatch(Type type, IDomainEvent eventToDispatch);
    }
}
