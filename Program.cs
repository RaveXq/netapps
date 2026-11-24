using System.Text;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Settings;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

Console.InputEncoding = Encoding.Unicode;
Console.OutputEncoding = Encoding.UTF8;

// ===== ФАЗА 1. РЕЄСТРАЦІЯ СЛУЖБ =====

var builder = Host.CreateApplicationBuilder(args);

var csb = new SqliteConnectionStringBuilder(
    builder.Configuration.GetConnectionString("Default")
    ?? throw new InvalidOperationException("Не знайдено ConnectionStrings:Default в appsettings.json"));
csb.DataSource = Path.Combine(AppContext.BaseDirectory, csb.DataSource);

builder.Services.AddDbContext<AppDbContext>(options => options
    .UseSqlite(csb.ConnectionString)
    .LogTo(SqlCommandCounter.OnLog,
        new[] { DbLoggerCategory.Database.Command.Name },
        LogLevel.Information));

builder.Services.AddScoped<ITelemetryRepository, TelemetryRepository>();
builder.Services.Configure<TelemetrySettings>(builder.Configuration.GetSection("Telemetry"));

// ===== ФАЗА 2. ПОБУДОВА =====

using var host = builder.Build();

// ===== ФАЗА 3. ВИКОРИСТАННЯ =====

using var scope = host.Services.CreateScope();
var services = scope.ServiceProvider;

await services.GetRequiredService<AppDbContext>().Database.MigrateAsync();
var repository = services.GetRequiredService<ITelemetryRepository>();
var settings = services.GetRequiredService<IOptions<TelemetrySettings>>().Value;

// === Наповнення (лише якщо база порожня) ===
if ((await repository.GetAllDevicesAsync()).Count == 0)
{
    foreach (var name in new[] { "sensor-07", "sensor-12", "sensor-19" })
    {
        var saved = await DeviceSeeder.SeedAsync(
            repository, name, settings.ReadingCount, settings.MinValue, settings.MaxValue);
        Console.WriteLine($"Створено '{name}'. Згенеровано: {settings.ReadingCount}, збережено: {saved}");
    }
}

// === Демонстрація 1: N+1, окремий запит на кожен пристрій ===
Console.WriteLine("\n--- N+1 ---");
SqlCommandCounter.Reset();
var devices = await repository.GetAllDevicesAsync();
foreach (var d in devices)
{
    var count = await repository.CountRecordsAsync(d.Id);
    Console.WriteLine($"  {d.Name}: {count}");
}
Console.WriteLine($"  SQL-команд: {SqlCommandCounter.Count}");

// === Демонстрація 2: проєкція, той самий результат одним запитом ===
Console.WriteLine("\n--- Проєкція ---");
SqlCommandCounter.Reset();
var summaries = await repository.GetSummariesAsync();
foreach (var s in summaries)
{
    Console.WriteLine($"  {s.Name}: {s.RecordsCount}");
}
Console.WriteLine($"  SQL-команд: {SqlCommandCounter.Count}");

// === Демонстрація 3: Include, пристрій разом з усіма показами ===
Console.WriteLine("\n--- Include ---");
SqlCommandCounter.Reset();
var withRecords = await repository.GetDeviceWithRecordsAsync(summaries[0].Id);
Console.WriteLine($"  '{withRecords?.Name}': показів {withRecords?.Records.Count}, SQL-команд: {SqlCommandCounter.Count}");

// === Демонстрація 4: CRUD на тимчасовому пристрої (стан бази не змінюється) ===
Console.WriteLine("\n--- CRUD ---");
var temp = await repository.AddDeviceAsync("temp-sensor");
await repository.RenameDeviceAsync(temp.Id, "temp-sensor-renamed");
Console.WriteLine($"  Видалено: {await repository.DeleteDeviceAsync(temp.Id)}");

Console.WriteLine("\n--- Індивідуальне завдання ---");
const double Threshold = 85;

Console.Write("Джерело шуму (вентилятор, двигун, фон): ");
var source = Console.ReadLine()?.Trim().ToLowerInvariant();
if (source != "вентилятор" && source != "двигун" && source != "фон")
{
    Console.WriteLine("  Введіть одне з джерел: вентилятор, двигун, фон.");
    return;
}

Console.WriteLine("\n--- Завдання А ---");
var statistics = await repository.GetNoiseSourceStatisticsAsync(source, Threshold);
if (statistics.Total == 0)
{
    Console.WriteLine("  Немає даних для обраного джерела.");
}
else
{
    Console.WriteLine($"  Джерело: {source}");
    Console.WriteLine($"  Показів вище {Threshold} дБ: {statistics.AboveThreshold} з {statistics.Total} ({statistics.Percentage:F2}%).");
}

Console.WriteLine("\n--- Завдання Б ---");
SqlCommandCounter.Reset();
var filteredDevice = await repository.GetDeviceWithFilteredReadingsAsync(summaries[0].Id, source, Threshold);
if (filteredDevice is null)
{
    Console.WriteLine("  Датчик не знайдено.");
}
else
{
    Console.WriteLine($"  '{filteredDevice.Name}': покази джерела «{source}» вище {Threshold} дБ");
    if (filteredDevice.Records.Count == 0)
    {
        Console.WriteLine("  Немає показів за заданою умовою.");
    }

    foreach (var r in filteredDevice.Records)
    {
        Console.WriteLine($"  {r.Timestamp:yyyy-MM-dd HH:mm:ss}  {r.Value:F2} дБ");
    }
}
Console.WriteLine($"  SQL-команд: {SqlCommandCounter.Count}");
