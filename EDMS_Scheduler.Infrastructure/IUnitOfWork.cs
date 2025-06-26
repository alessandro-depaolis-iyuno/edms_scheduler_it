using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Data.Entity;

namespace EDMS_Scheduler.Infrastructure
{
    public interface IUnitOfWork : IDisposable
    {
        DbSet<T> Set<T>() where T : class;

        
        void Commit();
        void Rollback();
    }
}
