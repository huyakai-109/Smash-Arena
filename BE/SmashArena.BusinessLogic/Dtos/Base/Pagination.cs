using SmashArena.Common.Constants;
using Microsoft.EntityFrameworkCore;

namespace SmashArena.BusinessLogic.Dtos.Base
{
    // One page of a query, counted and read asynchronously in the database.
    public class Pagination<T>
    {
        public int PageNumber { get; set; }

        public int PageSize { get; set; }

        public int TotalPages { get; set; }

        public int TotalItems { get; set; }

        public List<T> Items { get; set; } = [];

        public static async Task<Pagination<T>> CreateAsync(
            IQueryable<T> query,
            int pageNumber = GlobalConstants.PageConfig.Start,
            int pageSize = GlobalConstants.PageConfig.Length,
            CancellationToken cancellationToken = default)
        {
            pageNumber = Math.Max(pageNumber, GlobalConstants.PageConfig.Start);
            pageSize = pageSize <= 0 ? GlobalConstants.PageConfig.Length : Math.Min(pageSize, GlobalConstants.PageConfig.MaxLength);

            var totalItems = await query.CountAsync(cancellationToken);
            var items = await query
                .Skip((pageNumber - GlobalConstants.PageConfig.Start) * pageSize)
                .Take(pageSize)
                .ToListAsync(cancellationToken);

            return new Pagination<T>
            {
                PageNumber = pageNumber,
                PageSize = pageSize,
                TotalItems = totalItems,
                TotalPages = (int)Math.Ceiling((double)totalItems / pageSize),
                Items = items,
            };
        }

        public Pagination<TOut> Map<TOut>(Func<T, TOut> selector) => new()
        {
            PageNumber = PageNumber,
            PageSize = PageSize,
            TotalPages = TotalPages,
            TotalItems = TotalItems,
            Items = Items.Select(selector).ToList(),
        };
    }
}
