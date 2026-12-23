using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/dashboard")]
public class DashboardController(DashboardService service) : ControllerBase
{
    /// <summary>Genel Bakış kartları: salon, üye ve eğitmen sayıları.</summary>
    [HttpGet("getDashboardSummary")]
    [ProducesResponseType(typeof(DashboardSummaryDto), StatusCodes.Status200OK)]
    public ActionResult<DashboardSummaryDto> GetSummary()
    {
        return Ok(service.GetSummary());
    }
}
