using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Reflection;
using System.Web.Mvc;
using System.ComponentModel;
using System.ComponentModel.DataAnnotations;
using System.Resources;
using System.Globalization;
using System.Threading;

namespace EDMS_Scheduler.Infrastructure
{

    public static class EnumExtensions
    {
        public static Dictionary<TEnum, string> GetEnumValuesDictionary<TEnum>(Type resourceType)
        {

            bool isEnum = IsEnum<TEnum>();

            if (!isEnum)
                throw new ArgumentException("Tipo non enumerato");

            // if no resource specified, tries to find [LocalizationEnum]
            if (resourceType == null)
                resourceType = GetResourceType<TEnum>();

            var enumDictionary = new Dictionary<TEnum, string>();

            Type enumType = GetUnderlyingType<TEnum>();
            IEnumerable<TEnum> values = Enum.GetValues(enumType).Cast<TEnum>();

            foreach (var value in values)
            {
                string localizedString = GetLocalizedString<TEnum>(resourceType, value);
                enumDictionary.Add(value, localizedString);
            }

            return enumDictionary;
        }

        public static Dictionary<string, TEnum> GetEnumDescriptionsDictionary<TEnum>(Type resourceType)
        {

            bool isEnum = IsEnum<TEnum>();

            if (!isEnum)
                throw new ArgumentException("Tipo non enumerato");

            // if no resource specified, tries to find [LocalizationEnum]
            if (resourceType == null)
                resourceType = GetResourceType<TEnum>();

            var enumDictionary = new Dictionary<string, TEnum>(StringComparer.CurrentCultureIgnoreCase);

            Type enumType = GetUnderlyingType<TEnum>();
            IEnumerable<TEnum> values = Enum.GetValues(enumType).Cast<TEnum>();

            foreach (var value in values)
            {
                string localizedString = GetLocalizedString<TEnum>(resourceType, value);
                enumDictionary.Add(localizedString, value);
            }

            return enumDictionary;
        }

        public static IEnumerable<SelectListItem> GetSelectListItems<TEnum>(Type resourceType, int? selectedValue = null)
        {
            bool isEnum = IsEnum<TEnum>();

            if (!isEnum)
                throw new ArgumentException("TEnum must be an enumerated type");

            // System.Type fname = typeof(TEnum).GetCustomAttributes(true).GetValue(0);
            // System.Type ff = ((System.Attribute)(typeof(TEnum).GetCustomAttributes(true).GetValue(0))).TypeId;
            IEnumerable<SelectListItem> values = GetEnumValuesDictionary<TEnum>(resourceType).Select(x =>
                new SelectListItem
                {
                    Selected = selectedValue != null ? Convert.ToInt32(x.Key) == selectedValue ? true : false : false,
                    Text = x.Value,
                    Value = Convert.ToInt32(x.Key).ToString()
                }
            );

            return values;
        }

        public static IEnumerable<string> GetLocalisedTextList<TEnum>(Type resourceType, params TEnum[] exclude)
        {
            bool isEnum = IsEnum<TEnum>();

            if (!isEnum)
                throw new ArgumentException("TEnum must be an enumerated type");

            Type enumType = GetUnderlyingType<TEnum>();
            IEnumerable<TEnum> values = Enum.GetValues(enumType).Cast<TEnum>().Except(exclude);

            IEnumerable<string> result = values.Select(v => GetLocalizedString<TEnum>(resourceType, v));
            return result;
        }

        public static IEnumerable<SelectListItem> GetMultiSelectListItems<TEnum>(Type resourceType, int[] selectedValue = null)
        {
            bool isEnum = IsEnum<TEnum>();

            if (!isEnum)
                throw new ArgumentException("TEnum must be an enumerated type");

            // System.Type fname = typeof(TEnum).GetCustomAttributes(true).GetValue(0);
            // System.Type ff = ((System.Attribute)(typeof(TEnum).GetCustomAttributes(true).GetValue(0))).TypeId;
            IEnumerable<SelectListItem> values = GetEnumValuesDictionary<TEnum>(resourceType).Select(x =>
                new SelectListItem
                {
                    Selected = selectedValue != null ? selectedValue.Contains(Convert.ToInt32(x.Key)) ? true : false : false,
                    Text = x.Value,
                    Value = Convert.ToInt32(x.Key).ToString()
                }
            );



            return values;
        }

        public static IEnumerable<SelectListItem> GetSelectListItemsForNullableBool(Type resourceType, bool? selectedValue)
        {
            SelectListItem[] result = new SelectListItem[]{
                new SelectListItem { Value = null, Text = "ND", Selected = null == selectedValue },
                new SelectListItem { Value = true.ToString(), Text = "Si", Selected = true == selectedValue },
                new SelectListItem { Value = false.ToString(), Text = "No", Selected = false == selectedValue }
            };
            return result;
        }

        public static IEnumerable<SelectListItem> GetSelectListItemsForBool(Type resourceType, bool selectedValue)
        {
            SelectListItem[] result = new SelectListItem[]{
                new SelectListItem { Value = true.ToString(), Text = "Si", Selected = true == selectedValue },
                new SelectListItem { Value = false.ToString(), Text = "No", Selected = false == selectedValue }
            };
            return result;
        }



        public static bool IsEnum<T>()
        {
            return GetUnderlyingType<T>().IsEnum;
        }

        private static string GetLocalizedString<TEnum>(Type resourceType, TEnum value)
        {
            // precedence:
            // Gets value from resource file
            // if null, gets value from [Description] attribute
            // if null, gets value.ToString()

            Type type = GetUnderlyingType<TEnum>();
            string resourceKey = string.Format("{0}_{1}", type.Name, value.ToString());

            // try to get value from resource file
            string stringValue = ResourceHelper.LookupResource(resourceType, resourceKey);

            if (stringValue == null)
            {
                stringValue = GetDescription<TEnum>(value);
            }

            return stringValue;
        }

        private static Type GetResourceType<TEnum>()
        {
            var localizationAttribute = GetUnderlyingType<TEnum>()
                .GetCustomAttributes(typeof(LocalizationEnumAttribute), false)
                .FirstOrDefault();

            if (localizationAttribute != null)
                return ((LocalizationEnumAttribute)localizationAttribute).ResourceClassType;

            return null;
        }

        public static Type GetUnderlyingType<T>()
        {
            Type realModelType = typeof(T);
            Type underlyingType = Nullable.GetUnderlyingType(realModelType);

            if (underlyingType != null)
                return underlyingType;

            return realModelType;
        }

        public static string GetDescription<TEnum>(TEnum value)
        {
            Type enumType = typeof(TEnum);
            string enumFieldName = value.ToString();
            bool isFlag = enumType.GetCustomAttributes(false).Any(a => a.GetType() == (typeof(FlagsAttribute)));

            object[] attrs = enumType.GetCustomAttributes(typeof(LocalizationEnumAttribute), false);
            if (attrs.Length > 0)
            {
                LocalizationEnumAttribute attr = (LocalizationEnumAttribute)attrs[0];
                string enumClassName = enumType.Name;
                string enumName = enumType.GetField(enumFieldName).Name;
                return ResourceHelper.LookupResource(attr.ResourceClassType, string.Format("{0}_{1}", enumClassName, enumName));
            }
            return enumFieldName;
        }
    }
}
