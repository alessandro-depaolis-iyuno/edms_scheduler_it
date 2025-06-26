using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using EDMS_Scheduler.Infrastructure;
using EDMS_Scheduler.Model;

namespace EDMS_Scheduler.EDMS_Scheduler.Infrastructure
{
    public sealed class UnitOfWorkScopedManager<T> : UnitOfWorkManager<T> where T : IUnitOfWork
    {
        private T _objectContext;

        /// <summary>
        /// Returns the ObjectContext instance that belongs to the current ObjectContextScope.
        /// If currently no ObjectContextScope exists, a local instance of an ObjectContext 
        /// class is returned.
        /// </summary>
        public override T ObjectContext
        {
            get
            {
                if (UnitOfWorkScope<T>.CurrentUnitOfWork != null)
                    return UnitOfWorkScope<T>.CurrentUnitOfWork;
                else
                {
                    if (_objectContext == null)
                        _objectContext = IoC.Resolve<T>();

                    return _objectContext;
                }
            }
        }
    }
}
