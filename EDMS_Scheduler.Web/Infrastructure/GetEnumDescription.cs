using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Web;
using System.ComponentModel;
namespace Web.Infrastructure
{
    public static class GetEnumDescription
    {
        public static string GetDescription<T>(this int value)
        {
            var field = typeof(T).GetFields(BindingFlags.Public | BindingFlags.Static).SingleOrDefault<FieldInfo>(x => value.Equals(x.GetRawConstantValue()));
            var attr = Attribute.GetCustomAttribute(field, typeof(DescriptionAttribute)) as DescriptionAttribute;
            if (attr != null)
                return attr.Description;
            else
                return field.Name;
        }


      

    }

}