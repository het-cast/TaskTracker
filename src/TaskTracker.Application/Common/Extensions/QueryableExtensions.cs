using Microsoft.EntityFrameworkCore;
using TaskTracker.Application.Common.Models;

namespace TaskTracker.Application.Common.Extensions;

internal static class QueryableExtensions
{
    // Takes an IQueryable so Count/Skip/Take become SQL (COUNT(*), OFFSET, LIMIT),
    // not in-memory operations. The caller must apply OrderBy first: paging an
    // unordered query gives non-deterministic pages.
    public static async Task<PagedResponse<T>> ToPagedResponseAsync<T>(
        this IQueryable<T> query,
        int page,
        int pageSize,
        CancellationToken cancellationToken
    )
    {
        int totalCount = await query.CountAsync(cancellationToken);

        List<T> items = await query
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        return new PagedResponse<T>(items, page, pageSize, totalCount);
    }
}
