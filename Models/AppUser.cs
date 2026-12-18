// Models/AppUser.cs
using IoTTelemetryLab.Security;

namespace IoTTelemetryLab.Models;

public class AppUser
{
    public int Id { get; set; }
    public string UserName { get; set; } = string.Empty;
    public string PasswordHash { get; set; } = string.Empty;
    public string Role { get; set; } = Roles.User;
    public string Scope { get; set; } = string.Empty;
}
