using System;
using System.Collections.Generic;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Web;

namespace EDMS_Scheduler.Web.Infrastructure.DataTableAjax
{
    public static class QueryHelper
    {
        private static readonly MethodInfo OrderByMethod =
            typeof(Queryable).GetMethods().Single(method =>
           method.Name == "OrderBy" && method.GetParameters().Length == 2);

        private static readonly MethodInfo OrderByDescendingMethod =
            typeof(Queryable).GetMethods().Single(method =>
           method.Name == "OrderByDescending" && method.GetParameters().Length == 2);

        public static bool PropertyExists<T>(this IQueryable<T> source, string propertyName)
        {
            return typeof(T).GetProperty(propertyName, BindingFlags.IgnoreCase |
                BindingFlags.Public | BindingFlags.Instance) != null;
        }
        public static Func<T, object> GetPropertyFunc<T>(string property)
        {
            try
            {
                var parameter = Expression.Parameter(typeof(T), "obj");

                Expression body = parameter;
                foreach (var member in property.Split('.'))
                {
                    var prop = Expression.PropertyOrField(body, member);
                    body = Expression.Condition(Expression.Equal(body, Expression.Default(body.Type)), Expression.Default(prop.Type), prop);
                }

                // conversion from Toutput to object
                Expression converted = Expression.Convert(body, typeof(object));

                return Expression.Lambda<Func<T, object>>(converted, parameter).Compile();

                //return (Func<T, object>)Expression.Lambda(body, parameter).Compile();
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
        public static Func<TSource, object> GenericEvaluateOrderBy<TSource>
            (string propertyName)
        {
            var type = typeof(TSource);
            var parameter = Expression.Parameter(type, "p");
            var propertyReference = Expression.Property(parameter,
                    propertyName);
            return Expression.Lambda<Func<TSource, object>>
                    (propertyReference, new[] { parameter }).Compile();
        }
        private static string GetDbFieldName(PropertyInfo propertyInfo)
        {
            var fieldMapAttribute =
                 propertyInfo.GetCustomAttributes(typeof(DbFieldMapAttribute), false).FirstOrDefault();
            var dbFieldName = fieldMapAttribute != null ?
                    ((DbFieldMapAttribute)fieldMapAttribute).Field : propertyInfo.Name;
            return dbFieldName;
        }
        public static MemberExpression NestedExpressionProperty(Expression expression, string propertyName)
        {
            string[] parts = propertyName.Split('.');
            int partsL = parts.Length;

            return (partsL > 1)
                ?
                Expression.Property(
                    NestedExpressionProperty(
                        expression,
                        parts.Take(partsL - 1)
                            .Aggregate((a, i) => a + "." + i)
                    ),
                    parts[partsL - 1])
                :
                Expression.Property(expression, propertyName);
        }

        public static Expression getexpr(ParameterExpression paramterExpression, string propertyName)
        {
            if (!propertyName.Contains("."))
            {
                return Expression.Property(paramterExpression, propertyName);

            }
            else if (propertyName.Split('.').Length == 2)
            {
                return Expression.Property(Expression.Property(paramterExpression, propertyName.Split('.')[0]), propertyName.Split('.')[1]);

            }
            else if (propertyName.Split('.').Length == 3)
            {
                return Expression.Property(Expression.Property(Expression.Property(paramterExpression, propertyName.Split('.')[0]), propertyName.Split('.')[1]), propertyName.Split('.')[2]);

            }
            return Expression.Property(paramterExpression, propertyName);
        }

        public static IQueryable<T> OrderByProperty<T>(this IQueryable<T> source, string propertyName, bool asc)
        {

            if (typeof(T).GetProperty(propertyName.Contains(".") ? propertyName.Split('.')[0] : propertyName, BindingFlags.IgnoreCase | BindingFlags.Public | BindingFlags.Instance) == null)
            {
                return OrderByProperty<T>(source, typeof(T).Name == "TimeLineDetail" ? "IdTimeLine" : "CreationDate", asc);
            }

            ParameterExpression paramterExpression = Expression.Parameter(typeof(T));


            Expression orderByProperty = getexpr(paramterExpression, propertyName);
            //propertyName.Contains(".") ? Expression.Property(Expression.Property(paramterExpression, propertyName.Split('.')[0]), propertyName.Split('.')[1]): Expression.Property(paramterExpression, propertyName);
            LambdaExpression lambda = Expression.Lambda(orderByProperty, paramterExpression);
            MethodInfo genericMethod = asc ? OrderByMethod.MakeGenericMethod(typeof(T), orderByProperty.Type) : OrderByDescendingMethod.MakeGenericMethod(typeof(T), orderByProperty.Type);
            object ret = genericMethod.Invoke(null, new object[] { source, lambda });
            return (IQueryable<T>)ret;
        }
        public static IQueryable<T> OrderByPropertyGrouped<T>(
         this IQueryable<T> source, string propertyName, bool asc)
        {


            ParameterExpression paramterExpression = Expression.Parameter(typeof(T));


            Expression orderByProperty = getexprGrouped(paramterExpression, propertyName);
            //propertyName.Contains(".") ? Expression.Property(Expression.Property(paramterExpression, propertyName.Split('.')[0]), propertyName.Split('.')[1]): Expression.Property(paramterExpression, propertyName);
            LambdaExpression lambda = Expression.Lambda(orderByProperty, paramterExpression);
            MethodInfo genericMethod = asc ? QueryHelper.OrderByMethod.MakeGenericMethod(typeof(T), orderByProperty.Type) : OrderByDescendingMethod.MakeGenericMethod(typeof(T), orderByProperty.Type);
            object ret = genericMethod.Invoke(null, new object[] { source, lambda });
            return (IQueryable<T>)ret;
        }
        public static Expression getexprGrouped(ParameterExpression paramterExpression, string propertyName)
        {
            if (!propertyName.Contains("."))
            {
                return Expression.Property(paramterExpression, propertyName);

            }
            else if (propertyName.Split('.').Length == 2)
            {
                return Expression.Property(Expression.Property(paramterExpression, propertyName.Split('.')[0]), propertyName.Split('.')[1]);

            }
            else if (propertyName.Split('.').Length == 3)
            {
                return Expression.Property(Expression.Property(Expression.Property(paramterExpression, propertyName.Split('.')[0]), propertyName.Split('.')[1]), propertyName.Split('.')[2]);

            }
            return Expression.Property(paramterExpression, propertyName);
        }

        public static IQueryable<T> OrderByPropertyDescending<T>(
            this IQueryable<T> source, string propertyName)
        {
            if (typeof(T).GetProperty(propertyName, BindingFlags.IgnoreCase |
                BindingFlags.Public | BindingFlags.Instance) == null)
            {
                return null;
            }
            ParameterExpression paramterExpression = Expression.Parameter(typeof(T));
            Expression orderByProperty = Expression.Property(paramterExpression, propertyName);
            LambdaExpression lambda = Expression.Lambda(orderByProperty, paramterExpression);
            MethodInfo genericMethod = OrderByDescendingMethod.MakeGenericMethod(typeof(T), orderByProperty.Type);
            object ret = genericMethod.Invoke(null, new object[] { source, lambda });
            return (IQueryable<T>)ret;
        }

        public static IQueryable<T> GenericOrderByProperty<T>(this IQueryable<T> source, string propertyName, bool asc)
        {
            if (string.IsNullOrEmpty(propertyName))
            {
                return source;
            }

            var parameter = Expression.Parameter(typeof(T), "x");
            var body = BuildPropertyExpression<T>(parameter, propertyName);

            if (body == null)
            {
                return source;
            }

            var lambda = Expression.Lambda(body, parameter);
            var methodName = asc ? "OrderBy" : "OrderByDescending";
            var resultExpression = Expression.Call(typeof(Queryable), methodName, new[] { typeof(T), body.Type }, source.Expression, Expression.Quote(lambda));

            return source.Provider.CreateQuery<T>(resultExpression);
        }

        private static Expression BuildPropertyExpression<T>(Expression parameter, string propertyName)
        {
            var properties = propertyName.Split('.');
            Expression body = parameter;

            foreach (var property in properties)
            {
                if (property.Contains("("))
                {
                    // Subquery
                    var subquery = property.Substring(property.IndexOf("(") + 1, property.Length - property.IndexOf("(") - 2);
                    var subqueryParts = subquery.Split(new[] { "=>" }, StringSplitOptions.RemoveEmptyEntries);
                    if (subqueryParts.Length != 2)
                    {
                        throw new ArgumentException("Invalid subquery syntax: " + subquery);
                    }

                    var subqueryMethod = typeof(Queryable).GetMethods().FirstOrDefault(m => m.Name == property.Substring(0, property.IndexOf("(")) && m.GetParameters().Length == 2);
                    var subqueryParameter = Expression.Parameter(GetElementType(body.Type), subqueryParts[0].Trim());
                    var subqueryLambda = Expression.Lambda(BuildPropertyExpression<T>(subqueryParameter, subqueryParts[1].Trim()), subqueryParameter);

                    if (IsICollection(body.Type))
                    {
                        var asQueryableMethod = typeof(Queryable).GetMethods().FirstOrDefault(m => m.Name == "AsQueryable" && m.GetParameters().Length == 1);
                        var asQueryableExpression = Expression.Call(asQueryableMethod.MakeGenericMethod(GetElementType(body.Type)), body);
                        body = asQueryableExpression;
                    }

                    var subqueryExpression = Expression.Call(subqueryMethod.MakeGenericMethod(GetElementType(body.Type), subqueryLambda.Body.Type), body, subqueryLambda);
                    body = subqueryExpression;
                }
                else
                {
                    // Regular property
                    body = Expression.Property(body, property);
                }
            }

            return body;
        }

        private static Type GetElementType(Type type)
        {
            if (type.IsGenericType && (type.GetGenericTypeDefinition() == typeof(IEnumerable<>) || type.GetGenericTypeDefinition() == typeof(IQueryable<>) || IsICollection(type)))
            {
                return type.GetGenericArguments()[0];
            }
            return type;
        }

        private static bool IsICollection(Type type)
        {
            return type.IsGenericType && type.GetGenericTypeDefinition() == typeof(ICollection<>);
        }

    }

    [AttributeUsage(AttributeTargets.Property, AllowMultiple = false, Inherited = false)]
    public class DbFieldMapAttribute : Attribute
    {
        public string Field { get; set; }
        public DbFieldMapAttribute(string field)
        {
            Field = field;
        }
    }
}