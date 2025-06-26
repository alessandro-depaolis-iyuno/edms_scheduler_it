
using Microsoft.Practices.Unity;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using Microsoft.Practices.ServiceLocation;

namespace EDMS_Scheduler.Infrastructure
{
    public static class IoC
    {
        static IUnityContainer container;

        static IoC()
        {
            container = ServiceLocator.Current.GetInstance<IUnityContainer>();
        }

        public static void Register<T>(T instance)
        {
            container.RegisterInstance<T>(instance);
        }

        public static void Register<T>(string name, T instance)
        {
            container.RegisterInstance<T>(name, instance);
        }

        public static void RegisterType<TFrom, TTo>() where TTo : TFrom
        {
            container.RegisterType<TFrom, TTo>();
        }

        public static void RegisterType<TFrom, TTo>(params InjectionMember[] injectionMember) where TTo : TFrom
        {
            container.RegisterType<TFrom, TTo>(injectionMember);
        }

        public static void RegisterType<TFrom, TTo>(string name, params InjectionMember[] injectionMember) where TTo : TFrom
        {
            container.RegisterType<TFrom, TTo>(name, injectionMember);
        }

        public static void RegisterType<TFrom, TTo>(string name, LifetimeManager lifetimeManager, params InjectionMember[] injectionMember) where TTo : TFrom
        {
            container.RegisterType<TFrom, TTo>(name, lifetimeManager, injectionMember);
        }

        public static void RegisterType<TFrom, TTo>(string name) where TTo : TFrom
        {
            container.RegisterType<TFrom, TTo>(name);
        }

        public static T Resolve<T>()
        {
            return container.Resolve<T>();
        }

        public static object Resolve(Type type)
        {
            return container.Resolve(type);
        }

        public static T Resolve<T>(string name)
        {
            return container.Resolve<T>(name);
        }

        public static IEnumerable<T> ResolveAll<T>()
        {
            return container.ResolveAll<T>();
        }

        public static IEnumerable<object> ResolveAll(Type type)
        {
            return container.ResolveAll(type);
        }

    }
}
