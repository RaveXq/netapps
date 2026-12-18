using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using IoTTelemetryLab.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize]   // будь-який автентифікований користувач
public class DevicesController : ControllerBase
{
    private readonly ITelemetryRepository _repository;
    private readonly ILogger<DevicesController> _logger;

    public DevicesController(ITelemetryRepository repository, ILogger<DevicesController> logger)
    {
        _repository = repository;
        _logger = logger;
    }

    [HttpGet]
    public async Task<ActionResult<List<DeviceSummary>>> GetAll(CancellationToken ct)
        => await _repository.GetSummariesAsync(ct);

    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceSummary>> GetById(int id, CancellationToken ct)
    {
        var summary = await _repository.GetSummaryAsync(id, ct);
        if (summary is null) return NotFound();
        return summary;
    }

    [HttpPost]
    [Authorize(Roles = Roles.Admin)]   // додатково: лише адміністратор
    public async Task<ActionResult<DeviceSummary>> Create(DeviceNameRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();

        if (await _repository.DeviceNameExistsAsync(name, ct: ct))
        {
            _logger.LogWarning("Спроба створити пристрій із наявною назвою {DeviceName}", name);
            return Problem(
                title: "Конфлікт даних",
                detail: $"Пристрій '{name}' уже існує.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var device = await _repository.AddDeviceAsync(name, ct);
        _logger.LogInformation("Створено пристрій {DeviceId} з назвою {DeviceName}", device.Id, device.Name);

        return CreatedAtAction(nameof(GetById), new { id = device.Id },
            new DeviceSummary(device.Id, device.Name, 0));
    }

    [HttpPut("{id:int}")]
    [Authorize(Roles = Roles.Admin)]   // додатково: лише адміністратор
    public async Task<IActionResult> Rename(int id, DeviceNameRequest request, CancellationToken ct)
    {
        var name = request.Name.Trim();

        if (await _repository.DeviceNameExistsAsync(name, id, ct))
        {
            _logger.LogWarning("Спроба перейменувати пристрій {DeviceId} у наявну назву {DeviceName}", id, name);
            return Problem(
                title: "Конфлікт даних",
                detail: $"Пристрій '{name}' уже існує.",
                statusCode: StatusCodes.Status409Conflict);
        }

        var found = await _repository.RenameDeviceAsync(id, name, ct);
        if (!found) return NotFound();

        _logger.LogInformation("Пристрій {DeviceId} перейменовано на {DeviceName}", id, name);
        return NoContent();
    }

    [HttpDelete("{id:int}")]
    [Authorize(Roles = Roles.Admin)]   // додатково: лише адміністратор
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await _repository.DeleteDeviceAsync(id, ct);
        if (!deleted) return NotFound();

        _logger.LogInformation("Видалено пристрій {DeviceId} разом з його показами", id);
        return NoContent();
    }
}
