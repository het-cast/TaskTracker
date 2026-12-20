using Microsoft.Extensions.DependencyInjection;
using TaskTracker.Application.Projects;
using TaskTracker.Application.Tags;
using TaskTracker.Application.TaskItems;

namespace TaskTracker.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        // Scoped = one instance per HTTP request, matching the scoped DbContext they depend on.
        services.AddScoped<IProjectService, ProjectService>();
        services.AddScoped<ITagService, TagService>();
        services.AddScoped<ITaskItemService, TaskItemService>();
        return services;
    }
}
