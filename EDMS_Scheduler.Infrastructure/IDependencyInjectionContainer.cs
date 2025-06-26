using System.Collections;
using System.Collections.Generic;

namespace EDMS_Scheduler.Infrastructure
{
    public interface IDependencyInjectionContainer
    {
        void Register<T>(T instance);
        void Register<T>(string name, T instance);
        void RegisterType<TFrom, TTo>() where TTo : TFrom;
        void RegisterType<TFrom, TTo>(string name) where TTo : TFrom;
        T Resolve<T>();
        T Resolve<T>(string name);
        IEnumerable<T> ResolveAll<T>();
        T Resolve<T>(T existing);
        T Resolve<T>(T existing, string name);
    }
}
