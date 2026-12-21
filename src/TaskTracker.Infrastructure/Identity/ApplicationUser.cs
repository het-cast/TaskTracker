using Microsoft.AspNetCore.Identity;

namespace TaskTracker.Infrastructure.Identity;

// IdentityUser<Guid>: Guid keys like every other table (default would be string ids).
// Lives in Infrastructure, not Domain: it inherits an Identity framework type,
// and Domain must reference nothing. Domain refers to users only by id (Project.OwnerId).
public sealed class ApplicationUser : IdentityUser<Guid>
{
    public ApplicationUser()
    {
        // Same time-ordered Guid v7 as BaseEntity (IdentityUser doesn't generate one itself).
        Id = Guid.CreateVersion7();
    }
}
