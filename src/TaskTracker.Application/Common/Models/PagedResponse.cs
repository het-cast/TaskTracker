namespace TaskTracker.Application.Common.Models;

// The only envelope the API allows: list endpoints need paging metadata next to the items.
public sealed record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount)
{
    // Computed (get-only) properties are still serialised by System.Text.Json.
    public int TotalPages => (int)Math.Ceiling(TotalCount / (double)PageSize);

    public bool HasPreviousPage => Page > 1;

    public bool HasNextPage => Page < TotalPages;
}
