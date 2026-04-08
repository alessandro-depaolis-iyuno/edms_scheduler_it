using EDMS_Scheduler.Model;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Data.Common;
using System.Data.Entity;
using System.Data.Entity.Infrastructure;
using System.Data.Entity.Infrastructure.Interception;
using System.Data.Entity.ModelConfiguration.Conventions;
using System.Data.Entity.Validation;
using System.Data.SqlTypes;
using System.Linq;
using System.Text;
using System.Web;


namespace EDMS_Scheduler.Infrastructure
{
    public partial class EDMSDbContext : DbContext, IEDMSUnitOfWork
    {
        log4net.ILog log = log4net.LogManager.GetLogger(System.Reflection.MethodBase.GetCurrentMethod().DeclaringType);
        public EDMSDbContext()
            : this("EDMS_SCHEDULER")
        {
            DbInterception.Add(new EDMSCommandInterceptor());
        }

        public EDMSDbContext(DbConnection existingConnection)
            : base(existingConnection, true)
        {
            DbInterception.Add(new EDMSCommandInterceptor());
        }

        public EDMSDbContext(string nameOrConnectionString)
            : base(nameOrConnectionString)
        {
            DbInterception.Add(new EDMSCommandInterceptor());
        }

        public DbSet<User> Utenti { get; set; }
        public DbSet<Roles> Ruoli { get; set; }
        public DbSet<Client> Clienti { get; set; }
        public DbSet<Laboratorio> Laboratori { get; set; }
        public DbSet<Progetto> Progetti { get; set; }
        public DbSet<TimeLine> TimeLines { get; set; }
        public DbSet<Status> Stati { get; set; }
        public DbSet<Risorsa> Risorse { get; set; }
        public DbSet<Activity> Activities { get; set; }
        public DbSet<Turni> Turni { get; set; }
        public DbSet<ChangeLog> ChangeLogs { get; set; }

        public DbSet<Holiday> Holidays { get; set; }
        public DbSet<Office> Offices { get; set; }
        public DbSet<PaymentLine> PaymentLines { get; set; }
        public DbSet<LogUploadPaymentLine> LogUploadPaymentLines { get; set; }
        public DbSet<Service> Service { get; set; }

        public DbSet<WorkOrderFromEDMS> WorkOrderFromEDMS { get; set; }
        public DbSet<PurchaseOrder> PurchaseOrders { get; set; }
        public DbSet<POStatus> PoStatus { get; set; }
        public DbSet<Vendor> Vendor { get; set; }
        public DbSet<PONumber> PONumber { get; set; }

        public DbSet<PoDocuments> PoDocuments { get; set; }
        public DbSet<POResourcesInfo> PoResourcesInfos { get; set; }
        public DbSet<POProjectInfo> POProjectInfos { get; set; }
        public DbSet<TransferDetails> TransferDetails { get; set; }
        public DbSet<TransferStatus> TransferStatus { get; set; }
        public DbSet<TranfserDetailHistory> TranfserDetailHistory { get; set; }

        public DbSet<Supplier> Suppliers { get; set; }
        public DbSet<Category> Categories { get; set; }
        public DbSet<Product> Products { get; set; }
        public DbSet<Warehouse> Warehouses { get; set; }
        public DbSet<ProductStock> ProductStocks { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderDetail> OrderDetails { get; set; }
        public DbSet<WarehouseMovement> WarehouseMovements { get; set; }

        protected override void OnModelCreating(DbModelBuilder modelBuilder)
        {

#if CONFIGPRD
            Database.SetInitializer<EDMSDbContext>(null);
#endif
            Database.SetInitializer<EDMSDbContext>(null);
            modelBuilder.Conventions.Remove<PluralizingTableNameConvention>();


           // base.OnModelCreating(modelBuilder);
            modelBuilder.Entity<ProjectActivity>().HasKey(e => new { e.idProject, e.idActivity });
            //    modelBuilder.Entity<TimeLine>().HasOptional(e => e.Risorsa);
            modelBuilder.Entity<User>().HasMany(e => e.Roleses).WithMany(p => p.Utenti).Map(m =>
            {
                m.MapLeftKey("IdUtente");
                m.MapRightKey("IdRuolo");
                m.ToTable("UserRoles");
            });
            modelBuilder.Entity<User>().HasMany(e => e.Projects).WithMany(p => p.ProjectUsers).Map(m =>
            {
                m.MapLeftKey("IdUser");
                m.MapRightKey("IdProgetto");
                m.ToTable("UsersProject");
            });
            modelBuilder.Entity<Laboratorio>()
              .HasOptional(x => x.ParentStudio)
              .WithMany(x => x.ChildStudios)
              .HasForeignKey(x => x.IdParent);
            modelBuilder.Entity<TransferDetails>()
            .HasMany(td => td.TranfserDetailHistory)
            .WithRequired(h => h.TransferDetails)  // Assumi che ci sia una prop di navigazione inversa
            .HasForeignKey(h => h.IdTransferDetail)
        .WillCascadeOnDelete(true);  // Importante!
                                     //modelBuilder.Entity<PurchaseOrder>().HasMany(e => e.Resources).WithMany(p => p.PurchaseOrders).Map(m =>
                                     //{
                                     //    m.MapLeftKey("IdPurchaseOrder");
                                     //    m.MapRightKey("IdRisorsa");
                                     //    m.ToTable("PurchaseOrderRisorsa");
                                     //});
                                     //modelBuilder.Entity<PurchaseOrder>().HasMany<Vendor>(s=>s.Vendors);
                                     //      modelBuilder.Entity<Risorsa>().HasMany(r => r.Timelines).WithOptional(x => x.QualityChecker).Map(m => m.MapKey("idQualityChecker"));

            //modelBuilder.Entity<TimeLine>().HasMany(e => e.Risorse).WithMany(p => p.Timelines).Map(m =>
            //{
            //    m.MapLeftKey("IdTimeline");
            //    m.MapRightKey("idrisorsa");
            //    m.ToTable("ResourcesTimeline");
            //});

            // Relazione Prodotto-Fornitore
            modelBuilder.Entity<Product>()
                .HasRequired(p => p.Supplier)
                .WithMany(f => f.Products)
                .HasForeignKey(p => p.SupplierId)
                .WillCascadeOnDelete(false);

            // Relazione Prodotto-Categoria
            modelBuilder.Entity<Product>()
                .HasRequired(p => p.Category)
                .WithMany(c => c.Products)
                .HasForeignKey(p => p.CategoryId)
                .WillCascadeOnDelete(false);

            // Relazione StockProdotto-Prodotto-Magazzino (una tabella di join con attributi aggiuntivi)
            modelBuilder.Entity<ProductStock>()
                .HasRequired(s => s.Product)
                .WithMany(p => p.ProductStocks)
                .HasForeignKey(s => s.ProductId)
                .WillCascadeOnDelete(false);

            modelBuilder.Entity<ProductStock>()
                .HasRequired(s => s.Warehouse)
                .WithMany(m => m.ProductStocks)
                .HasForeignKey(s => s.WarehouseId)
                .WillCascadeOnDelete(false);

            // Relazione Ordine-Fornitore
            modelBuilder.Entity<Order>()
                .HasRequired(o => o.Supplier)
                .WithMany(f => f.Orders)
                .HasForeignKey(o => o.SupplierId)
                .WillCascadeOnDelete(false);

            // Relazione DettaglioOrdine-Ordine
            modelBuilder.Entity<OrderDetail>()
                .HasRequired(d => d.Order)
                .WithMany(o => o.OrderDetails)
                .HasForeignKey(d => d.OrderId)
                .WillCascadeOnDelete(false);

            // Relazione DettaglioOrdine-Prodotto
            modelBuilder.Entity<OrderDetail>()
                .HasRequired(d => d.Product)
                .WithMany(p => p.OrderDetails)
                .HasForeignKey(d => d.ProductId)
                .WillCascadeOnDelete(false);


            base.OnModelCreating(modelBuilder);
        }

        protected override void Dispose(bool disposing)
        {
            base.Dispose(disposing);
            if (disposing)
            {
                if (DomainEvents.Deferred != null)
                    DomainEvents.Deferred.ClearDeferred();
            }
        }

        object GetPrimaryKeyValue(DbEntityEntry entry)
        {
            var objectStateEntry = ((IObjectContextAdapter)this).ObjectContext.ObjectStateManager.GetObjectStateEntry(entry.Entity);
            return objectStateEntry.EntityKey.EntityKeyValues[0].Value;
        }



        public override int SaveChanges()
        {
            var modifiedEntities = ChangeTracker.Entries()
                .Where(p => p.State == EntityState.Modified).ToList();
            var delInfo = ChangeTracker.Entries()
            .Where(t => t.State == EntityState.Deleted)
            .Select(t => new
            {
                Original = t.OriginalValues.PropertyNames.ToDictionary(pn => pn, pn => t.OriginalValues[pn]),

            });
            var addedAuditedEntities = ChangeTracker.Entries()
    .Where(p => p.State == EntityState.Added).ToList();

            var now = DateTime.UtcNow;
            User user = this.Utenti.Where(u => u.UserName == HttpContext.Current.User.Identity.Name).SingleOrDefault();


            var deletedEntries = ChangeTracker.Entries()
           .Where(e => e.State == EntityState.Deleted)
           .ToList();


            if (deletedEntries.Any())
            {
                Console.WriteLine("=== ANALISI ENTITÀ IN ELIMINAZIONE ===");
                foreach (var entry in deletedEntries)
                {
                    Console.WriteLine($"Entità in eliminazione: {entry.Entity.GetType().Name}");

                    // Identifica l'ID dell'entità che stiamo eliminando
                    var idProperty = entry.Entity.GetType().GetProperties()
                        .FirstOrDefault(p => p.GetCustomAttributes(typeof(KeyAttribute), true).Any());

                    if (idProperty != null)
                    {
                        var idValue = idProperty.GetValue(entry.Entity);
                        Console.WriteLine($"  ID: {idProperty.Name} = {idValue}");

                        // Cerca tutte le entità che potrebbero fare riferimento a questa
                        var entityType = entry.Entity.GetType();

                        // Questo loop analizza tutte le entità tracciate dal contesto
                        foreach (var relatedEntry in ChangeTracker.Entries())
                        {
                            var relatedType = relatedEntry.Entity.GetType();

                            // Se l'entità non è quella che stiamo eliminando
                            if (relatedEntry != entry)
                            {
                                // Cerca proprietà che potrebbero essere foreign key verso l'entità eliminata
                                var potentialFKs = relatedType.GetProperties()
                                    .Where(p =>
                                    {
                                        var fkAttr = p.GetCustomAttributes(typeof(ForeignKeyAttribute), true).FirstOrDefault();
                                        if (fkAttr == null) return false;

                                        // Controlla se la proprietà di navigazione referenzia il tipo che stiamo eliminando
                                        string navPropName = ((ForeignKeyAttribute)fkAttr).Name;
                                        var navProp = relatedType.GetProperty(navPropName);

                                        return navProp != null &&
                                               (navProp.PropertyType == entityType ||
                                                navProp.PropertyType.IsAssignableFrom(entityType));
                                    });

                                foreach (var fkProp in potentialFKs)
                                {
                                    var fkValue = fkProp.GetValue(relatedEntry.Entity);
                                    if (fkValue != null && fkValue.Equals(idValue))
                                    {
                                        Console.WriteLine($"  POTENZIALE FK PROBLEMATICA TROVATA:");
                                        Console.WriteLine($"    Entità dipendente: {relatedType.Name}");
                                        Console.WriteLine($"    Proprietà FK: {fkProp.Name} = {fkValue}");

                                        // Controlla se la proprietà è nullable
                                        var propType = fkProp.PropertyType;
                                        bool isNullable = propType.IsGenericType && propType.GetGenericTypeDefinition() == typeof(Nullable<>);
                                        Console.WriteLine($"    FK è nullable: {isNullable}");

                                        // Controlla lo stato dell'entità dipendente
                                        Console.WriteLine($"    Stato dell'entità dipendente: {relatedEntry.State}");
                                    }
                                }
                            }
                        }
                    }
                }
            }
            if (delInfo.Count() > 0)
            {


                string serialized = string.Empty;
                foreach (var deleted in delInfo.ToList())
                {
                    foreach (var info in deleted.Original)
                    {
                        serialized += info.Key + "|" + info.Value + ",";
                    }

                }
                var test = ChangeTracker.Entries()
                    .Where(t => t.State == EntityState.Deleted)
                    .Select(x => x.Entity.GetType()).SingleOrDefault();
                ChangeLog log1 = new ChangeLog()
                {
                    EntityName = (test.BaseType).FullName,
                    PrimaryKeyValue = null,
                    PropertyName = null,
                    OldValue = serialized,
                    NewValue = null,
                    DateChanged = now,
                    UserId = user.IdUtente,
                    OperationType = (int)OperationType.Delete
                };
                ChangeLogs.Add(log1);
            }
            foreach (var change in modifiedEntities)
            {
                var entityName = change.Entity.GetType().Name;
                var primaryKey = GetPrimaryKeyValue(change);
                var xxx = delInfo.GetType();
                var yyy = xxx;
                int idprogetto = 0;
                foreach (var prop in change.OriginalValues.PropertyNames)
                {
                    if (prop.ToUpper().Contains("PROGETTO"))
                    {
                        idprogetto = Convert.ToInt32(change.CurrentValues[prop]);
                    }
                    if (change.OriginalValues[prop] == null && change.State == EntityState.Modified)
                    {
                        continue;
                    }
                    var knownTypes = new List<Type> { typeof(string), typeof(string) };
                    var originalValue = change.OriginalValues[prop].ToString();
                    var currentValue = change.State == EntityState.Modified ? change.CurrentValues[prop] != null ? change.CurrentValues[prop].ToString() : null : null;
                    if (originalValue != currentValue && prop != "DispatcherJwtToken")
                    {
                        ChangeLog logupd = new ChangeLog()
                        {
                            EntityName = entityName,
                            PrimaryKeyValue = primaryKey.ToString(),
                            PropertyName = prop,
                            OldValue = originalValue,
                            NewValue = currentValue,
                            DateChanged = now,
                            UserId = user.IdUtente,
                            OperationType = (int)OperationType.Modify,
                            IdProject = idprogetto
                        };
                        try
                        {
                            ChangeLogs.Add(logupd);
                        }
                        catch (DbEntityValidationException e)
                        {
                            string message = e.InnerException != null && !string.IsNullOrEmpty(e.InnerException.Message) ? e.InnerException.Message : e.Message;
                            log.Error($"Error saving in db: {message} - user {user.UserName}");
                            foreach (var eve in e.EntityValidationErrors)
                            {
                                Console.WriteLine("Entity of type \"{0}\" in state \"{1}\" has the following validation errors:",
            eve.Entry.Entity.GetType().Name, eve.Entry.State);
                                foreach (var ve in eve.ValidationErrors)
                                {
                                    Console.WriteLine("- Property: \"{0}\", Error: \"{1}\"",
                                        ve.PropertyName, ve.ErrorMessage);
                                }
                            }
                            throw;
                        }

                    }
                }
            }
            int ret = 0;
            try
            {

    //            var allEntries = ChangeTracker.Entries()
    //.Where(e => e.State == EntityState.Added || e.State == EntityState.Modified)
    //.ToList();

    //            foreach (var entry in allEntries)
    //            {
    //                foreach (var propName in entry.CurrentValues.PropertyNames)
    //                {
    //                    var value = entry.CurrentValues[propName];
    //                    if (value is DateTime dtVal)
    //                    {
    //                        if (dtVal < new DateTime(1753, 1, 1) || dtVal == DateTime.MinValue)
    //                        {
    //                            var msg = $"INVALID DATETIME - Entity: {entry.Entity.GetType().Name}, Property: {propName}, Value: {dtVal}";
    //                            log.Error(msg);
    //                            throw new Exception(msg);
    //                        }
    //                    }
    //                }
    //            }

                ret = base.SaveChanges();
            }
            catch (DbEntityValidationException e)
            {
                var innermost = e.InnerException;
                while (innermost?.InnerException != null)
                {
                    innermost = innermost.InnerException;
                }
                string message = innermost?.Message ?? e.Message;
                log.Error($"Error saving in db DbEntityValidationException: {message} - user {user.UserName}");
                 
                Console.WriteLine("=== VALIDATION ERRORS ===");
                foreach (var eve in e.EntityValidationErrors)
                {
                    Console.WriteLine($"Entity of type '{eve.Entry.Entity.GetType().Name}' in state '{eve.Entry.State}' has validation errors:");
                    foreach (var ve in eve.ValidationErrors)
                    {
                        Console.WriteLine($"- Property: '{ve.PropertyName}', Error: '{ve.ErrorMessage}'");
                    }
                }
                
                throw;
            }
            catch (DbUpdateException e)
            {
                // Get the deepest inner exception
                var innermost = e.InnerException;
                while (innermost?.InnerException != null)
                {
                    innermost = innermost.InnerException;
                }
                string message = innermost?.Message ?? e.Message;
                log.Error($"Error saving in db DbUpdateException: {message} - user {user.UserName}");

                
                Console.WriteLine("=== UPDATE EXCEPTION ===");
                Console.WriteLine($"Message: {e.Message}");
                if (e.InnerException != null)
                {
                    Console.WriteLine($"Inner exception: {e.InnerException.Message}");
                    if (e.InnerException.InnerException != null)
                    {
                        Console.WriteLine($"Inner inner exception: {e.InnerException.InnerException.Message}");
                    }
                }

                // Log specific entity information from the exception
                if (e.Entries.Any())
                {
                    Console.WriteLine("Problem entities:");
                    foreach (var entry in e.Entries)
                    {
                        Console.WriteLine($"Entity: {entry.Entity.GetType().Name}, State: {entry.State}");

                        // Esamina tutti i campi DateTime dell'entità
                        var dateTimeProps = entry.Entity.GetType().GetProperties()
                            .Where(p => p.PropertyType == typeof(DateTime) || p.PropertyType == typeof(DateTime?))
                            .ToList();

                        Console.WriteLine("DateTime properties:");
                        foreach (var dtProp in dateTimeProps)
                        {
                            var value = dtProp.GetValue(entry.Entity);
                            Console.WriteLine($"  Property: {dtProp.Name} = {value}");

                            // Controlla se il valore è fuori dal range valido per SQL Server (datetime)
                            if (value != null)
                            {
                                DateTime dtValue = value is DateTime ? (DateTime)value : ((DateTime?)value).Value;

                                // SQL Server datetime ha un range da 1753-01-01 a 9999-12-31
                                if (dtValue < new DateTime(1753, 1, 1) || dtValue > new DateTime(9999, 12, 31))
                                {
                                    Console.WriteLine($"  !!! INVALID DATETIME VALUE IN {dtProp.Name}: {dtValue} !!!");
                                    Console.WriteLine($"  SQL Server datetime range: 1753-01-01 to 9999-12-31");
                                    
                                    log.Error(($"  !!! INVALID DATETIME VALUE IN {dtProp.Name}: {dtValue} !!!"));
                                }
                            }
                        }

                        // Ottieni tutte le proprietà di navigazione
                        var navigations = entry.Entity.GetType().GetProperties()
                            .Where(p => p.PropertyType.IsClass && p.PropertyType != typeof(string))
                            .ToList();

                        foreach (var navProp in navigations)
                        {
                            var value = navProp.GetValue(entry.Entity);
                            Console.WriteLine($"  Navigation property: {navProp.Name} = {(value == null ? "NULL" : "Not NULL")}");
                        }

                        // Ottieni tutte le proprietà foreign key
                        var fkProps = entry.Entity.GetType().GetProperties()
                            .Where(p => p.GetCustomAttributes(typeof(ForeignKeyAttribute), true).Any())
                            .ToList();

                        foreach (var fkProp in fkProps)
                        {
                            var value = fkProp.GetValue(entry.Entity);
                            Console.WriteLine($"  FK property: {fkProp.Name} = {value}");
                        }
                    }
                }

                throw;
            }
            catch (Exception e)
            {
                var innermost = e.InnerException;
                while (innermost?.InnerException != null)
                {
                    innermost = innermost.InnerException;
                }
                string message = innermost?.Message ?? e.Message;
                log.Error($"Error saving in db DbUpdateException: {message} - user {user.UserName}");
                Console.WriteLine($"=== GENERAL EXCEPTION: {e.GetType().Name} ===");
                Console.WriteLine($"Message: {e.Message}");
                throw;
            }
             
            string addserialized = string.Empty;

            if (addedAuditedEntities.Count > 0)
            {
                foreach (var added in addedAuditedEntities)
                {
                    foreach (var prop in added.OriginalValues.PropertyNames)
                    {
                        {
                            var currentValue = added.CurrentValues[prop] != null
                                ? added.CurrentValues[prop].ToString()
                                : string.Empty;

                            addserialized += prop + "|" + currentValue + ",";
                        }

                    }
                }

                ChangeLog logadd = new ChangeLog()
                {
                    EntityName = addedAuditedEntities[0].Entity.GetType().Name,
                    PrimaryKeyValue = null,
                    PropertyName = null,
                    OldValue = null,
                    NewValue = addserialized,
                    DateChanged = now,
                    UserId = user.IdUtente,
                    OperationType = (int)OperationType.Add
                };
                ChangeLogs.Add(logadd);
            }

            return base.SaveChanges();
        }
        #region IUnitOfWork Members

        DbSet<T> IUnitOfWork.Set<T>()
        {
            return Set<T>();
        }



        public void Commit()
        {
            this.SaveChanges();
            DomainEvents.Deferred.ExecuteDeferred();
        }

        public void Rollback()
        {
            DomainEvents.Deferred.ClearDeferred();
        }
        string MyDictionaryToJson(Dictionary<string, List<string>> dict)
        {
            var entries = dict.Select(d =>
                string.Format("\"{0}\": [{1}]", d.Key, string.Join(",", d.Value)));
            return "{" + string.Join(",", entries) + "}";
        }
        #endregion
    }
}
