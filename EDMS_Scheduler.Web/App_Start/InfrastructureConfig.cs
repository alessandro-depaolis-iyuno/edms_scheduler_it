using System;
using System.Collections.Generic;
using System.Configuration;
using System.Linq;
using System.Reflection;
using System.Web;
using System.Web.Mvc;
using EDMS_Scheduler.Infrastructure;
using Microsoft.Practices.Unity;

namespace EDMS_Scheduler.Web.App_Start
{
    public class InfrastructureConfig
    {
        public static void RegisterIoC()
        {
            UnityDependencyInjectionContainer.RegisterWithServiceLocator();
            ControllerBuilder.Current.SetControllerFactory(new DependencyControllerFactory());
            IoC.RegisterType<IDomainEventDispatcher, IoCEventDispatcher>();


            IoC.RegisterType<IEDMSUnitOfWork, EDMSDbContext>(new InjectionConstructor());



        }

        public static void RegisterDomainEventsDispatcher()
        {
            DomainEvents.Dispatcher = new IoCEventDispatcher();
        }

        public static void RegisterDomainEvents()
        {
            string[] assembliesNames = new string[] { "EDMS_Scheduler.Domain.EventHandlers" };
            IEnumerable<Assembly> assemblies = AppDomain.CurrentDomain.GetAssemblies()
                .Where(a => !a.IsDynamic)
                .Where(a => assembliesNames.Contains(a.CodeBase));
            foreach (var assembly in assemblies)
                RegisterDomainEventsInAssembly(assembly);
        }

        private static void RegisterDomainEventsInAssembly(Assembly assembly)
        {
            var q = from type in assembly.GetTypes()
                    where type.GetGenericTypeDefinition() == typeof(IDomainEventHandler<>)
                    select type;
        }
    }
}