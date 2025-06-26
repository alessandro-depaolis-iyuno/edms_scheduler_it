using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;

namespace EDMS_Scheduler.Infrastructure
{
    public interface IDomainEventHandler
    {
        void Handle(IDomainEvent @event);
    }

    /// <summary>
    /// Handles events of class <typeparamref name="T"/>.
    /// </summary>
    /// <typeparam name="T">Type of event.</typeparam>
    public interface IDomainEventHandler<T> : IDomainEventHandler where T : IDomainEvent
    {
        /// <summary>
        /// Handles the event.
        /// </summary>
        /// <param name="event">Event object.</param>
        void Handle(T @event);
    }
}
