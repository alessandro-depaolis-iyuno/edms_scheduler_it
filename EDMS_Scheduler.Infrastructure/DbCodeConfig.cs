using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Data.Entity.Infrastructure.Interception;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Infrastructure
{
    public class DbCodeConfig:DbConfiguration
    {
        public DbCodeConfig()
        {
            this.AddInterceptor(new DbCommandInterceptor());
        }
    }
}
