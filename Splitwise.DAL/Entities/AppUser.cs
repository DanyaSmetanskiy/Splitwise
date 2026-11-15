using Microsoft.AspNetCore.Identity;

namespace Splitwise.DAL.Entities;

// Користувач (Microsoft Identity). Email/UserName/PasswordHash вже є в IdentityUser.
public class AppUser : IdentityUser
{
}
