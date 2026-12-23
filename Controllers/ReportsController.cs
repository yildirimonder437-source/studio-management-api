using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/reports")]
[Produces("application/json")]
public class ReportsController(ReportService service) : ControllerBase
{
    /// <summary>Haftalık ve aylık tahsilat ile bekleyen aidatlar (ayrı alanlar). date verilmezse bugün kullanılır.</summary>
    [HttpGet("getCollectionReport")]
    [ProducesResponseType(typeof(CollectionReportDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<CollectionReportDto> GetCollectionReport([FromQuery] DateOnly? date)
        => Ok(service.GetCollectionReport(date));

    /// <summary>Son N ayın tahsilat / bekleyen dökümü (varsayılan 6 ay).</summary>
    [HttpGet("getMonthlyReport")]
    [ProducesResponseType(typeof(IReadOnlyList<MonthlyReportRowDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<IReadOnlyList<MonthlyReportRowDto>> GetMonthlyReport([FromQuery] int months = 6, [FromQuery] DateOnly? date = null)
        => Ok(service.GetMonthlyReport(months, date));
}
