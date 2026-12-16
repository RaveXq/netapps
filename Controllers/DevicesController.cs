using IoTTelemetryLab.Contracts;
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/[controller]")]
public class DevicesController : ControllerBase
{
    private readonly ITelemetryRepository _repository;

    public DevicesController(ITelemetryRepository repository)
    {
        _repository = repository;
    }

    // GET api/devices
    [HttpGet]
    public async Task<ActionResult<List<DeviceSummary>>> GetAll(CancellationToken ct)
        => await _repository.GetSummariesAsync(ct);

    // GET api/devices/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<DeviceSummary>> GetById(int id, CancellationToken ct)
    {
        var summary = await _repository.GetSummaryAsync(id, ct);
        if (summary is null) return NotFound();
        return summary;
    }

    // POST api/devices      тіло: { "name": "sensor-21" }
    [HttpPost]
    public async Task<ActionResult<DeviceSummary>> Create(DeviceNameRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Назва пристрою не може бути порожньою.");
        }

        if (await _repository.DeviceNameExistsAsync(name, ct: ct))
        {
            return Conflict($"Пристрій '{name}' уже існує.");
        }

        var device = await _repository.AddDeviceAsync(name, ct);
        var response = new DeviceSummary(device.Id, device.Name, 0);

        // 201 Created + заголовок Location: /api/devices/{id}
        return CreatedAtAction(nameof(GetById), new { id = device.Id }, response);
    }

    // PUT api/devices/5     тіло: { "name": "new-name" }
    [HttpPut("{id:int}")]
    public async Task<IActionResult> Rename(int id, DeviceNameRequest request, CancellationToken ct)
    {
        var name = request.Name?.Trim();
        if (string.IsNullOrWhiteSpace(name))
        {
            return BadRequest("Назва пристрою не може бути порожньою.");
        }

        if (await _repository.DeviceNameExistsAsync(name, id, ct))
        {
            return Conflict($"Пристрій '{name}' уже існує.");
        }

        var found = await _repository.RenameDeviceAsync(id, name, ct);
        if (!found) return NotFound();
        return NoContent();
    }

    // DELETE api/devices/5
    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id, CancellationToken ct)
    {
        var deleted = await _repository.DeleteDeviceAsync(id, ct);
        if (!deleted) return NotFound();
        return NoContent();   // покази видаляються каскадом (ЛР3)
    }
}
