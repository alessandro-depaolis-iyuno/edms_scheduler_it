using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Practices.Unity;
using Microsoft.Practices.ServiceLocation;

namespace EDMS_Scheduler.Infrastructure
{
    public class UnityDependencyInjectionContainer : IDependencyInjectionContainer
    {
        private readonly IUnityContainer container;

        public static void RegisterWithServiceLocator()
        {
            UnityServiceLocator locator = new UnityServiceLocator(new UnityContainer());
            ServiceLocator.SetLocatorProvider(() => locator);
        }

        public UnityDependencyInjectionContainer(IUnityContainer c)
        {
            this.container = c;
        }

        public void Register<T>(T instance)
        {
            this.container.RegisterInstance<T>(instance);
        }

        public void Register<T>(string name, T instance)
        {
            this.container.RegisterInstance<T>(name, instance);
        }

        public void RegisterType<TFrom, TTo>() where TTo : TFrom
        {
            this.container.RegisterType<TFrom, TTo>();
        }

        public void RegisterType<TFrom, TTo>(string name) where TTo : TFrom
        {
            this.container.RegisterType<TFrom, TTo>(name);
        }

        public T Resolve<T>()
        {
            return (T)this.container.Resolve(typeof(T));
        }

        public T Resolve<T>(string name)
        {
            return (T)this.container.Resolve(typeof(T), name);
        }

        public IEnumerable<T> ResolveAll<T>()
        {
            return this.container.ResolveAll<T>();
        }

        public T Resolve<T>(T existing)
        {
            return (T)this.container.BuildUp(existing);
        }

        public T Resolve<T>(T existing, string name)
        {
            return (T)this.container.BuildUp(existing, name);
        }
    }
}
