using Microsoft.AspNetCore.Identity;

namespace TaskManagement.Infrastructure.Identity;

public class ApplicationUser : IdentityUser<Guid>
{
    public required string DisplayName { get; set; }
}
