using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Aidat takibi (tüm üyeler). Tek üyenin aylık aidat tanımı MembersController'dadır.
[ApiController]
[Route("api/dues")]
[Produces("application/json")]
public class DuesController(DueService service) : ControllerBase
{
    /// <summary>Aidat listesi. period=2026-12 ve status=all|paid|pending filtreleri isteğe bağlıdır.</summary>
    [HttpGet("getDues")]
    [ProducesResponseType(typeof(IReadOnlyList<DueListItemDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<IReadOnlyList<DueListItemDto>> GetDues([FromQuery] string? period, [FromQuery] string? status)
        => Ok(service.GetDues(period, status));

    /// <summary>Yeni aidat. Örnek: {"memberId":3,"period":"2026-12","amount":1000,"isPaid":false}</summary>
    [HttpPost("createDue")]
    [ProducesResponseType(typeof(DueListItemDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<DueListItemDto> Create(DueCreateRequest request)
    {
        var due = service.CreateDue(request);
        return Created($"/api/dues/getDues?period={due.Period}", due);
    }

    /// <summary>Ödendi / bekliyor durumunu değiştirir. Örnek: {"isPaid":true}</summary>
    [HttpPut("updateDueStatus/{memberId:int}/{period}")]
    [ProducesResponseType(typeof(DueListItemDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<DueListItemDto> UpdateStatus(int memberId, string period, DueStatusRequest request)
        => Ok(service.UpdateStatus(memberId, period, request));

    /// <summary>Hatalı aidat kaydını siler. Üye ve diğer dönemler korunur.</summary>
    [HttpDelete("deleteDue/{memberId:int}/{period}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public IActionResult Delete(int memberId, string period)
    {
        service.DeleteDue(memberId, period);
        return NoContent();
    }
}
