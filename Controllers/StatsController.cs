// Controllers/StatsController.cs
using IoTTelemetryLab.Data;
using IoTTelemetryLab.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace IoTTelemetryLab.Controllers;

[ApiController]
[Route("api/stats")]
[Authorize]
public class StatsController : ControllerBase
{
    private readonly ITelemetryRepository _repository;

    public StatsController(ITelemetryRepository repository)
    {
        _repository = repository;
    }

    // GET api/stats/sources/exceedance?source=двигун&threshold=85
    [HttpGet("sources/exceedance")]
    public async Task<ActionResult<NoiseSourceStatistics>> GetSourceExceedance(
        string? source, double threshold = 0, CancellationToken ct = default)
        => await _repository.GetNoiseSourceStatisticsAsync(source, threshold, ct);
}
