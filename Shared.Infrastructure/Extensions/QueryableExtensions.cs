using Microsoft.EntityFrameworkCore;
using Shared.Domain.Pagination;
using Shared.Domain.Primitives;
using System.Linq.Expressions;
using System.Reflection;

namespace Shared.Infrastructure.Extensions
{
    public static class QueryableExtensions
    {
        /// <summary>
        /// Applies filters, sorting, and pagination to any IQueryable.
        /// Returns a PagedResult with total count and items.
        /// </summary>
        public static async Task<PagedResult<T>> ToPagedResultAsync<T>(
            this IQueryable<T> query,
            PagedRequest request,
            CancellationToken cancellationToken = default)
        {
            // Apply all filters (AND logic)
            foreach (var filter in request.Filters)
            {
                query = query.ApplyFilter(filter);
            }

            // Apply sorting
            if (!string.IsNullOrWhiteSpace(request.SortBy))
            {
                query = query.ApplySort(request.SortBy, request.SortDescending);
            }

            // Total count before pagination (for TotalPages calculation)
            var totalCount = await query.CountAsync(cancellationToken);

            if (totalCount == 0)
                return PagedResult<T>.Empty(request.Page, request.PageSize);

            // Clamp page and pageSize to valid ranges
            var page = request.Page < 1 ? PaginationDefaults.DefaultPage : request.Page;
            var pageSize = request.PageSize is < 1 or > PaginationDefaults.MaxPageSize
                ? PaginationDefaults.DefaultPageSize
                : request.PageSize;

            var items = await query
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return PagedResult<T>.Create(items, totalCount, page, pageSize);
        }

        /// <summary>
        /// Applies a single dynamic filter to the query using expression trees.
        /// Supports: =, !=, >, <, >=, <=, Contains, StartsWith, EndsWith.
        /// Column supports dot notation for nested properties: "Address.City".
        /// Only properties marked <see cref="SearchableAttribute"/> can be filtered on —
        /// anything else is silently skipped (fail-closed), so sensitive columns can't be probed.
        /// </summary>
        public static IQueryable<T> ApplyFilter<T>(this IQueryable<T> query, FilterCriteria filter)
        {
            if (string.IsNullOrWhiteSpace(filter.Column) || string.IsNullOrWhiteSpace(filter.Value))
                return query;

            var parameter = Expression.Parameter(typeof(T), "x");

            // Resolve the (possibly nested) column, requiring every hop to be whitelisted.
            if (!TryResolveSearchableProperty(parameter, filter.Column, out var property))
                return query; // unknown or non-whitelisted column — skip this filter safely

            var propertyType = GetUnderlyingType(((MemberExpression)property).Member);

            // Convert the string value to the actual property type
            object? typedValue;
            try
            {
                typedValue = ConvertValue(filter.Value, propertyType);
            }
            catch (Exception ex) when (ex is InvalidCastException or FormatException or OverflowException or ArgumentException)
            {
                // Value cannot be converted to property type — skip this filter
                return query;
            }

            // A nullable column (Guid?, DateTime?, int?) must be compared with a constant of the same nullable
            // type: Expression.Equal(Guid?, Guid) is not defined and used to surface as a 500.
            var constant = Expression.Constant(typedValue, property.Type);

            Expression comparison = filter.Operator switch
            {
                FilterOperator.Equals              => Expression.Equal(property, constant),
                FilterOperator.NotEquals           => Expression.NotEqual(property, constant),
                FilterOperator.GreaterThan         => Expression.GreaterThan(property, constant),
                FilterOperator.LessThan            => Expression.LessThan(property, constant),
                FilterOperator.GreaterThanOrEqual  => Expression.GreaterThanOrEqual(property, constant),
                FilterOperator.LessThanOrEqual     => Expression.LessThanOrEqual(property, constant),
                FilterOperator.Contains            => BuildStringMethod(property, constant, "Contains"),
                FilterOperator.StartsWith          => BuildStringMethod(property, constant, "StartsWith"),
                FilterOperator.EndsWith            => BuildStringMethod(property, constant, "EndsWith"),
                _                                  => throw new NotSupportedException($"Filter operator '{filter.Operator}' is not supported.")
            };

            var lambda = Expression.Lambda<Func<T, bool>>(comparison, parameter);
            return query.Where(lambda);
        }

        /// <summary>
        /// Applies dynamic sorting on a property by name (dot notation supported).
        /// Only properties marked <see cref="SearchableAttribute"/> can be sorted on —
        /// anything else leaves the query unsorted (fail-closed), so ordering can't leak
        /// the relative values of sensitive columns.
        /// </summary>
        public static IQueryable<T> ApplySort<T>(this IQueryable<T> query, string sortBy, bool descending)
        {
            var parameter = Expression.Parameter(typeof(T), "x");

            if (!TryResolveSearchableProperty(parameter, sortBy, out var property))
                return query; // unknown or non-whitelisted column — ignore the sort request

            var lambda = Expression.Lambda(property, parameter);
            var methodName = descending ? "OrderByDescending" : "OrderBy";

            var result = Expression.Call(
                typeof(Queryable),
                methodName,
                [typeof(T), property.Type],
                query.Expression,
                Expression.Quote(lambda));

            return query.Provider.CreateQuery<T>(result);
        }

        // Walks a (possibly dotted) property path from the parameter, requiring EVERY hop to be
        // decorated with [Searchable]. Fail-closed: returns false if any segment is missing or
        // not whitelisted, so clients can only ever filter/sort on explicitly-allowed columns.
        private static bool TryResolveSearchableProperty(ParameterExpression parameter, string path, out Expression property)
        {
            property = parameter;

            foreach (var member in path.Split('.'))
            {
                var propInfo = property.Type.GetProperty(member,
                    BindingFlags.Public | BindingFlags.Instance | BindingFlags.IgnoreCase);

                if (propInfo is null || !propInfo.IsDefined(typeof(SearchableAttribute), inherit: true))
                    return false;

                property = Expression.Property(property, propInfo);
            }

            return true;
        }

        // Converts the raw string filter value to the target property type.
        // Handles Guid and enums explicitly since Convert.ChangeType does not support them.
        private static object ConvertValue(string value, Type targetType)
        {
            if (targetType == typeof(Guid))
                return Guid.Parse(value);

            if (targetType.IsEnum)
                return Enum.Parse(targetType, value, ignoreCase: true);

            return Convert.ChangeType(value, targetType);
        }

        // Builds a string method call expression (Contains / StartsWith / EndsWith)
        private static Expression BuildStringMethod(Expression property, Expression constant, string methodName)
        {
            var method = typeof(string).GetMethod(methodName, [typeof(string)])
                ?? throw new InvalidOperationException($"String method '{methodName}' not found.");
            return Expression.Call(property, method, constant);
        }

        // Unwraps Nullable<T> to get the underlying type
        private static Type GetUnderlyingType(MemberInfo member)
        {
            var memberType = member switch
            {
                PropertyInfo p => p.PropertyType,
                FieldInfo f    => f.FieldType,
                _              => throw new ArgumentException("Member must be a property or field.")
            };
            return Nullable.GetUnderlyingType(memberType) ?? memberType;
        }
    }
}
