using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;


namespace EDMS_Scheduler.Infrastructure
{
    public class IoCEventDispatcher : IDomainEventDispatcher
    {
        public void Dispatch<TEvent>(TEvent eventToDispatch) where TEvent : IDomainEvent
        {
            foreach (var handler in IoC.ResolveAll<IDomainEventHandler<TEvent>>())
            {
                handler.Handle(eventToDispatch);
            }
        }

        public void Dispatch(Type type, IDomainEvent eventToDispatch)
        {
            foreach (var handler in IoC.ResolveAll(type))
            {
                if (handler is IDomainEventHandler)
                    ((IDomainEventHandler)handler).Handle(eventToDispatch);
            }
        }
    }
}
