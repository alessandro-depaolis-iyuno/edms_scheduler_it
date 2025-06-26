using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Resources;
using System.Reflection;
using System.Threading;

namespace EDMS_Scheduler.Infrastructure
{
    public static class ResourceHelper
    {
        static Dictionary<Type, ResourceManager> ResourceManagersCache = new Dictionary<Type, ResourceManager>();
        static object sync = new object();

        public static string LookupResource(Type resourceType, string resourceKey)
        {
            if (resourceType == null)
                return null;

            ResourceManager rm;
            if (!ResourceManagersCache.TryGetValue(resourceType, out rm))
            {
                lock (sync)
                {

                    PropertyInfo property = resourceType.GetProperty("ResourceManager", BindingFlags.Static | BindingFlags.NonPublic)
                        ?? resourceType.GetProperty("ResourceManager", BindingFlags.Static | BindingFlags.Public);
                    if (property != null)
                    {
                        rm = (ResourceManager)property.GetValue(null, null);
                        if (!ResourceManagersCache.ContainsKey(resourceType))
                            ResourceManagersCache.Add(resourceType, rm);
                    }
                }
            }

            if (rm != null)
                return rm.GetString(resourceKey, Thread.CurrentThread.CurrentUICulture);

            return null;
        }
    }
}
