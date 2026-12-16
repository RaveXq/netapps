using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/devices/{deviceId:int}/readings")]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryRepository _repository;

    public TelemetryController(ITelemetryRepository repository)
    {
        _repository = repository;
    }

    // GET api/devices/1/readings?take=20
    [HttpGet]
    public async Task<ActionResult<List<ReadingResponse>>> GetAll(
        int deviceId, int take = 50, CancellationToken ct = default)
    {
        if (!await _repository.DeviceExistsAsync(deviceId, ct)) return NotFound();

        take = Math.Clamp(take, 1, 500);   // тимчасове обмеження; повноцінна валідація - ЛР6
        var records = await _repository.GetReadingsAsync(deviceId, take, ct);
        return records.Select(ToResponse).ToList();
    }

    // GET api/devices/1/readings/42
    [HttpGet("{readingId:int}")]
    public async Task<ActionResult<ReadingResponse>> GetById(
        int deviceId, int readingId, CancellationToken ct)
    {
        var record = await _repository.GetReadingAsync(deviceId, readingId, ct);
        if (record is null) return NotFound();
        return ToResponse(record);
    }

    // POST api/devices/1/readings      тіло: { "value": 25.5 }
    [HttpPost]
    public async Task<ActionResult<ReadingResponse>> Create(
        int deviceId, CreateReadingRequest request, CancellationToken ct)
    {
        if (!await _repository.DeviceExistsAsync(deviceId, ct)) return NotFound();

        var timestamp = request.Timestamp ?? DateTime.UtcNow;
        var record = await _repository.AddReadingAsync(deviceId, request.Value, timestamp, ct);

        return CreatedAtAction(
            nameof(GetById),
            new { deviceId, readingId = record.Id },
            ToResponse(record));
    }

    // GET api/devices/1/readings/by-source?source=двигун&above=85
    [HttpGet("by-source")]
    public async Task<ActionResult<SourceReadingsResponse>> GetBySource(
        int deviceId, string? source, double above = 0, CancellationToken ct = default)
    {
        var device = await _repository.GetDeviceWithFilteredReadingsAsync(deviceId, source, above, ct);
        if (device is null) return NotFound();   // пристрою немає

        // Порожній Records - це не помилка: пристрій є, просто нічого не підпало під умову
        var readings = device.Records.Select(ToResponse).ToList();
        return new SourceReadingsResponse(
            device.Id, device.Name, source, above, readings.Count, readings);
    }

    // Відображення сутності на зовнішній контракт
    private static ReadingResponse ToResponse(TelemetryRecord r)
        => new(r.Id, r.DeviceId, r.Value, r.Timestamp);
}
