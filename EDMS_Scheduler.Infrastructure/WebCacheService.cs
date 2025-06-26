using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Web.Caching;
using System.Web;

namespace EDMS_Scheduler.Infrastructure
{
    public class WebCacheService : IWebCacheService
    {
        System.Web.Caching.Cache cache;

        public WebCacheService()
        {
            cache = HttpRuntime.Cache;
        }

        #region IWebCacheService Members

        public int Count
        {
            get { return cache.Count; }
        }

        public object this[string key]
        {
            get
            {
                return cache[key];
            }
            set
            {
                cache[key] = value;
            }
        }

        public object Get(string key)
        {
            return cache.Get(key);
        }

        public void Insert(string key, object value)
        {
            cache.Insert(key, value);
        }

        public void Insert(string key, object value, DateTime absoluteExpiration)
        {
            cache.Insert(key, value, null, absoluteExpiration, System.Web.Caching.Cache.NoSlidingExpiration);
        }

        public object Remove(string key)
        {
            return cache.Remove(key);
        }

        #endregion

        #region IEnumerable Members

        public System.Collections.IEnumerator GetEnumerator()
        {
            return cache.GetEnumerator();
        }

        #endregion
    }
}
