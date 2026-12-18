using IoTTelemetryLab.Models;

namespace IoTTelemetryLab.Data;

public interface ITelemetryRepository
{
    Task<Device> AddDeviceAsync(string name, CancellationToken ct = default);
    Task AddReadingsAsync(int deviceId, IEnumerable<TelemetryRecord> readings, CancellationToken ct = default);

    Task<List<Device>> GetAllDevicesAsync(CancellationToken ct = default);
    Task<Device?> GetDeviceWithRecordsAsync(int id, CancellationToken ct = default);
    Task<List<DeviceSummary>> GetSummariesAsync(CancellationToken ct = default);

    Task<bool> RenameDeviceAsync(int id, string newName, CancellationToken ct = default);
    Task<bool> DeleteDeviceAsync(int id, CancellationToken ct = default);

    Task<NoiseSourceStatistics> GetNoiseSourceStatisticsAsync(string? source, double threshold,
        CancellationToken ct = default);
    Task<Device?> GetDeviceWithFilteredReadingsAsync(int id, string? source, double threshold,
        CancellationToken ct = default);

    Task<bool> DeviceExistsAsync(int id, CancellationToken ct = default);
    Task<bool> DeviceNameExistsAsync(string name, int? exceptId = null, CancellationToken ct = default);
    Task<DeviceSummary?> GetSummaryAsync(int id, CancellationToken ct = default);
    Task<List<TelemetryRecord>> GetReadingsAsync(int deviceId, int take, CancellationToken ct = default);
    Task<TelemetryRecord?> GetReadingAsync(int deviceId, int readingId, CancellationToken ct = default);
    Task<TelemetryRecord> AddReadingAsync(int deviceId, double value, DateTime timestamp,
        string source, CancellationToken ct = default);
}
