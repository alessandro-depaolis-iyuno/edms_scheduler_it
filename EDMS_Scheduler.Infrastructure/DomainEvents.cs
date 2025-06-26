using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Infrastructure

{
    public sealed class DomainEvents
    {
        public static IDomainEventDispatcher Dispatcher { get; set; }

        private Queue<IDomainEvent> syncEventsQueue;
        private Queue<IDomainEvent> asyncEventsQueue;

        [ThreadStatic]
        private static DomainEvents deferredInstance;

        static DomainEvents()
        {
            try
            {
                DomainEvents.Dispatcher = IoC.Resolve<IDomainEventDispatcher>();
            }
            catch
            {
                DomainEvents.Dispatcher = new IoCEventDispatcher();
            }
        }

        private DomainEvents()
        {
            syncEventsQueue = new Queue<IDomainEvent>();
            asyncEventsQueue = new Queue<IDomainEvent>();
        }

        public static DomainEvents Deferred
        {
            get
            {
                if (deferredInstance == null)
                    deferredInstance = new DomainEvents();
                return deferredInstance;
            }
        }

        public void DeferredRaise<TEvent>(TEvent eventToRaise) where TEvent : IDomainEvent
        {
            syncEventsQueue.Enqueue(eventToRaise);
        }

        public void DeferredRaiseAsync<TEvent>(TEvent eventToRaise) where TEvent : IDomainEvent
        {
            asyncEventsQueue.Enqueue(eventToRaise);
        }

        public void ExecuteDeferred()
        {
            IDomainEvent evt;
            while (asyncEventsQueue.Any())
            {
                evt = asyncEventsQueue.Dequeue();
                DomainEvents.RaiseAsync(evt.GetType(), evt);
            }
            while (syncEventsQueue.Any())
            {
                evt = syncEventsQueue.Dequeue();
                DomainEvents.Raise(evt.GetType(), evt);
            }
        }

        public void ClearDeferred()
        {
            asyncEventsQueue.Clear();
            syncEventsQueue.Clear();
        }

        public static void Raise<TEvent>(TEvent eventToRaise) where TEvent : IDomainEvent
        {
            Dispatcher.Dispatch(eventToRaise);
        }

        public static void Raise(Type type, IDomainEvent eventToRaise)
        {
            Dispatcher.Dispatch(type, eventToRaise);
        }

        public static Task RaiseAsync<TEvent>(TEvent eventToRaise) where TEvent : IDomainEvent
        {
            return Task.Factory.StartNew(() =>
            {
                Dispatcher.Dispatch(eventToRaise);
            });
        }

        public static Task RaiseAsync(Type type, IDomainEvent eventToRaise)
        {
            return Task.Factory.StartNew(() =>
            {
                Dispatcher.Dispatch(type, eventToRaise);
            });
        }
    }
}
