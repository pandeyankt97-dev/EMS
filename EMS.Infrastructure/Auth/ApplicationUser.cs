namespace EMS.Infrastructure.Auth;

using Microsoft.AspNetCore.Identity;

public class ApplicationUser : IdentityUser
{
    public int? EmployeeId { get; set; }
}
