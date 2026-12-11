namespace TaskManagement.Application.Auth;

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string User = "User";

    public static string ResolvePrimaryRole(IEnumerable<string> roles)
    {
        var roleList = roles.ToArray();
        if (roleList.Contains(Admin, StringComparer.OrdinalIgnoreCase))
        {
            return Admin;
        }

        return roleList.FirstOrDefault() ?? User;
    }
}
