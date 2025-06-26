using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections;

namespace EDMS_Scheduler.Infrastructure
{
    public interface IWebCacheService : IEnumerable
    {
        int Count { get; }
        object this[string key] { get; set; }
        object Get(string key);
        void Insert(string key, object value);
        void Insert(string key, object value, DateTime absoluteExpiration);
        object Remove(string key);
    }
}
