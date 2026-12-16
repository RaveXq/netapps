// Data/DbInitializer.cs
using IoTTelemetryLab.Settings;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace IoTTelemetryLab.Data;

public static class DbInitializer
{
    private static readonly string[] DefaultDevices = { "sensor-07", "sensor-12", "sensor-19" };

    public static async Task InitializeAsync(IServiceProvider services, CancellationToken ct = default)
    {
        using var scope = services.CreateScope();
        var provider = scope.ServiceProvider;

        await provider.GetRequiredService<AppDbContext>().Database.MigrateAsync(ct);

        var repository = provider.GetRequiredService<ITelemetryRepository>();
        if ((await repository.GetAllDevicesAsync(ct)).Count > 0)
        {
            return;   // база вже наповнена
        }

        var settings = provider.GetRequiredService<IOptions<TelemetrySettings>>().Value;
        foreach (var name in DefaultDevices)
        {
            await DeviceSeeder.SeedAsync(
                repository, name, settings.ReadingCount, settings.MinValue, settings.MaxValue, ct);
        }
    }
}
