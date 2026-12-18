using IoTTelemetryLab.Models;
using IoTTelemetryLab.Security;
using IoTTelemetryLab.Settings;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace IoTTelemetryLab.Data;

public static class DbInitializer
{
    private static readonly string[] DefaultDevices = { "sensor-07", "sensor-12", "sensor-19" };

    // Лише для навчального проєкту! У реальних системах паролі не зберігають у коді.
    private static readonly (string UserName, string Password, string Role, string Scope)[] DefaultUsers =
    {
        ("admin", "Admin#12345", Roles.Admin, ""),
        ("user", "User#12345", Roles.User, ""),
        ("operator", "Operator#12345", Roles.User, "вентилятор,двигун")
    };

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;
        var logger = provider.GetRequiredService<ILoggerFactory>().CreateLogger("DbInitializer");

        await provider.GetRequiredService<AppDbContext>().Database.MigrateAsync(ct);

        await SeedDevicesAsync(provider, logger, ct);
        await SeedUsersAsync(provider, logger, ct);
    }

    private static async Task SeedDevicesAsync(IServiceProvider provider, ILogger logger, CancellationToken ct)
    {
        var repository = provider.GetRequiredService<ITelemetryRepository>();
        if ((await repository.GetAllDevicesAsync(ct)).Count > 0)
        {
            logger.LogInformation("Пристрої вже є в базі, початкове наповнення пропущено");
            return;
        }

        var settings = provider.GetRequiredService<IOptions<TelemetrySettings>>().Value;
        foreach (var name in DefaultDevices)
        {
            var saved = await DeviceSeeder.SeedAsync(
                repository, name, settings.ReadingCount, settings.MinValue, settings.MaxValue, ct);
            logger.LogInformation("Створено пристрій {DeviceName}, збережено показів: {SavedCount}", name, saved);
        }
    }

    private static async Task SeedUsersAsync(IServiceProvider provider, ILogger logger, CancellationToken ct)
    {
        var users = provider.GetRequiredService<IUserRepository>();
        var hasher = provider.GetRequiredService<IPasswordHasher<AppUser>>();

        foreach (var (userName, password, role, scope) in DefaultUsers)
        {
            if (await users.UserNameExistsAsync(userName, ct)) continue;

            var user = new AppUser { UserName = userName, Role = role, Scope = scope };
            user.PasswordHash = hasher.HashPassword(user, password);
            await users.AddAsync(user, ct);
            logger.LogWarning(
                "Створено тестового користувача {UserName} з роллю {Role} (лише для навчального проєкту)",
                userName, role);
        }
    }
}
