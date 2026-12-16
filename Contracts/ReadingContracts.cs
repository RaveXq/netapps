// Contracts/ReadingContracts.cs
namespace IoTTelemetryLab.Contracts;

public record CreateReadingRequest(double Value, DateTime? Timestamp);

public record ReadingResponse(int Id, int DeviceId, double Value, DateTime Timestamp);

public record SourceReadingsResponse(
    int DeviceId, string DeviceName, string? Source, double Above,
    int Count, List<ReadingResponse> Readings);
