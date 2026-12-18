// Data/UserRepository.cs
using IoTTelemetryLab.Models;
using Microsoft.EntityFrameworkCore;

namespace IoTTelemetryLab.Data;

public class UserRepository : IUserRepository
{
    private readonly AppDbContext _context;

    public UserRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<AppUser?> FindByUserNameAsync(string userName, CancellationToken ct = default)
        => await _context.Users.AsNoTracking().FirstOrDefaultAsync(u => u.UserName == userName, ct);

    public async Task<bool> UserNameExistsAsync(string userName, CancellationToken ct = default)
        => await _context.Users.AnyAsync(u => u.UserName == userName, ct);

    public async Task AddAsync(AppUser user, CancellationToken ct = default)
    {
        _context.Users.Add(user);
        await _context.SaveChangesAsync(ct);
    }
}
