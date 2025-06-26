using System;
using System.Collections.Generic;
using System.Data.Entity;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace EDMS_Scheduler.Infrastructure
{
    public  class BookingDbContext : DbContext
    {
        public BookingDbContext() : base("ConnectionStringBooking")
        {
            //   DbInterception.Add(new EDMSCommandInterceptor());

        }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {
            //modelBuilder.LogTo(Console.WriteLine);

            Database.SetInitializer<BookingDbContext>(new CreateDatabaseIfNotExists<BookingDbContext>());
        }
        //protected override void OnModelCreating(DbModelBuilder modelBuilder)
        //{
        //    //Database.SetInitializer<QRDbContext>(new CreateDatabaseIfNotExists<QRDbContext>());
        //    //Database.SetInitializer(new MigrateDatabaseToLatestVersion<QRDbContext, MigrateDBConfiguration>());

        //    if (!this.Database.Exists() || !this.Database.CompatibleWithModel(false))
        //    {
        //        var configuration = new DbMigrationsConfiguration();
        //        var migrator = new DbMigrator(configuration);
        //        migrator.Configuration.TargetDatabase = new DbConnectionInfo(this.Database.Connection.ConnectionString, "System.Data.SqlClient");
        //        var migrations = migrator.GetPendingMigrations();
        //        if (migrations.Any())
        //        {
        //            var scriptor = new MigratorScriptingDecorator(migrator);
        //            var script = scriptor.ScriptUpdate(null, migrations.Last());

        //            if (!string.IsNullOrEmpty(script))
        //            {
        //                this.Database.ExecuteSqlCommand(script);
        //            }
        //        }
        //    }
        //}
        //public class MigrateDBConfiguration : System.Data.Entity.Migrations.DbMigrationsConfiguration<QRDbContext>
        //{

        //}
    }
}
