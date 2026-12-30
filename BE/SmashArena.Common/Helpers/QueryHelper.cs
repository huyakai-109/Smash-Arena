using System.Linq.Expressions;
using System.Reflection;

namespace SmashArena.Common.Helpers
{
    public static class QueryHelper
    {
        // Sort by a property name coming from a request. Callers check the name
        // against an allow-list first (see ExampleService); an unknown name is a
        // programming error and throws.
        public static IQueryable<T> ApplySorting<T>(this IQueryable<T> query, string sortColumn, bool ascending) where T : class
        {
            var property = FindProperty<T>(sortColumn);
            var parameter = Expression.Parameter(typeof(T), "x");
            var body = Expression.Property(parameter, property);
            var keySelector = Expression.Lambda(body, parameter);

            var method = ascending ? nameof(Queryable.OrderBy) : nameof(Queryable.OrderByDescending);
            var call = Expression.Call(typeof(Queryable), method, [typeof(T), property.PropertyType], query.Expression, Expression.Quote(keySelector));

            return query.Provider.CreateQuery<T>(call);
        }

        public static IEnumerable<T> ApplySorting<T>(this IEnumerable<T> source, string sortColumn, bool ascending) where T : class
        {
            var property = FindProperty<T>(sortColumn);
            return ascending
                ? source.OrderBy(x => property.GetValue(x))
                : source.OrderByDescending(x => property.GetValue(x));
        }

        public static bool HasProperty<T>(string name) =>
            typeof(T).GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase) != null;

        private static PropertyInfo FindProperty<T>(string name) =>
            typeof(T).GetProperty(name, BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase)
            ?? throw new InvalidFilterCriteriaException($"The property '{name}' is not supported for sorting.");
    }
}
