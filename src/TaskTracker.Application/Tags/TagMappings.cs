using System.Linq.Expressions;
using TaskTracker.Domain.Entities;

namespace TaskTracker.Application.Tags;

internal static class TagMappings
{
    public static readonly Expression<Func<Tag, TagResponse>> ToResponse = t => new TagResponse(
        t.Id,
        t.Name
    );
}
