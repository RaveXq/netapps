// Data/IUserRepository.cs
using IoTTelemetryLab.Models;

namespace IoTTelemetryLab.Data;

public interface IUserRepository
{
    Task<AppUser?> FindByUserNameAsync(string userName, CancellationToken ct = default);
    Task<bool> UserNameExistsAsync(string userName, CancellationToken ct = default);
    Task AddAsync(AppUser user, CancellationToken ct = default);
}
