using System.ComponentModel.DataAnnotations;
using FluentValidation;
using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Security;
using IoTTelemetryLab.Validation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/devices/{deviceId:int}/readings")]
[Authorize]
public class TelemetryController : ControllerBase
{
    private readonly ITelemetryRepository _repository;
    private readonly IValidator<CreateReadingRequest> _validator;
    private readonly ILogger<TelemetryController> _logger;

    public TelemetryController(
        ITelemetryRepository repository,
        IValidator<CreateReadingRequest> validator,
        ILogger<TelemetryController> logger)
    {
        _repository = repository;
        _validator = validator;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<ReadingResponse>>> GetAll(
        int deviceId,
        [Range(1, 500, ErrorMessage = "Параметр take має бути в межах від 1 до 500.")] int take = 50,
        CancellationToken ct = default)
    {
        if (!await _repository.DeviceExistsAsync(deviceId, ct)) return NotFound();

        var records = await _repository.GetReadingsAsync(deviceId, take, ct);
        return records.Select(ToResponse).ToList();
    }

    [HttpGet("{readingId:int}")]
    public async Task<ActionResult<ReadingResponse>> GetById(int deviceId, int readingId, CancellationToken ct)
    {
        var record = await _repository.GetReadingAsync(deviceId, readingId, ct);
        if (record is null) return NotFound();
        return ToResponse(record);
    }

    [HttpPost]
    [Authorize(Policy = Policies.CanWriteReadings)]
    public async Task<ActionResult<ReadingResponse>> Create(
        int deviceId, CreateReadingRequest request, CancellationToken ct)
    {
        // Спершу перевіряємо вхідні дані: некоректний запит не повинен навантажувати базу
        var validation = await _validator.ValidateAsync(request, ct);
        if (!validation.IsValid)
        {
            validation.AddTo(ModelState);
            return ValidationProblem(ModelState);
        }

        // Точна перевірка: значення з запиту має входити в область користувача
        if (!User.IsInRole(Roles.Admin) && !User.HasClaim("source", request.Source!))
        {
            _logger.LogWarning("Користувач {UserName} не має доступу до джерела шуму {Source}",
                User.Identity?.Name, request.Source);
            return Forbid();
        }

        if (!await _repository.DeviceExistsAsync(deviceId, ct)) return NotFound();

        var timestamp = request.Timestamp ?? DateTime.UtcNow;
        // Value! безпечне: правило NotNull у валідаторі гарантує наявність значення
        var record = await _repository.AddReadingAsync(deviceId, request.Value!.Value, timestamp, request.Source!, ct);
        _logger.LogInformation("Додано показ {ReadingId} пристрою {DeviceId}", record.Id, deviceId);

        return CreatedAtAction(nameof(GetById), new { deviceId, readingId = record.Id }, ToResponse(record));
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

    private static ReadingResponse ToResponse(TelemetryRecord r)
        => new(r.Id, r.DeviceId, r.Value, r.Timestamp, r.Source);
}
