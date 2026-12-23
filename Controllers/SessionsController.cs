using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/sessions")]
[Produces("application/json")]
public class SessionsController(SessionService service) : ControllerBase
{
    /// <summary>Bugünkü oturumlar (Europe/Istanbul).</summary>
    [HttpGet("getTodaySessions")]
    [ProducesResponseType(typeof(IReadOnlyList<TodaySessionDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<TodaySessionDto>> GetToday() => Ok(service.GetToday());

    /// <summary>Ders programı; tarih ve salon filtresi isteğe bağlıdır.</summary>
    [HttpGet("getSessions")]
    [ProducesResponseType(typeof(IReadOnlyList<SessionDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<IReadOnlyList<SessionDto>> GetSessions([FromQuery] DateOnly? date, [FromQuery] int? roomId)
        => Ok(service.GetSessions(date, roomId));

    /// <summary>Tek oturum (doluluk bilgisiyle).</summary>
    [HttpGet("getSessionById/{id:int}")]
    [ProducesResponseType(typeof(SessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<SessionDto> GetById(int id) => Ok(service.GetById(id));

    /// <summary>Yeni oturum. Aynı salon veya eğitmen aynı saatte doluysa 409 döner.</summary>
    [HttpPost("createSession")]
    [ProducesResponseType(typeof(SessionDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<SessionDto> Create(SessionRequest request)
    {
        var session = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = session.Id }, session);
    }

    /// <summary>Oturumu günceller (başka salona taşıma dahil).</summary>
    [HttpPut("updateSession/{id:int}")]
    [ProducesResponseType(typeof(SessionDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<SessionDto> Update(int id, SessionRequest request) => Ok(service.Update(id, request));

    /// <summary>Oturumu ve o oturuma ait üye kayıtlarını siler. Üyeler, salon ve eğitmen korunur.</summary>
    [HttpDelete("deleteSession/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        service.Delete(id);
        return NoContent();
    }

    // ----------------------------- Üye–oturum kayıtları -----------------------------

    /// <summary>Bir oturuma kayıtlı üyeler (katılımcı listesi).</summary>
    [HttpGet("getSessionBookings/{id:int}")]
    [ProducesResponseType(typeof(IReadOnlyList<BookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<IReadOnlyList<BookingDto>> GetSessionBookings(int id) => Ok(service.GetSessionBookings(id));

    /// <summary>Bir üyenin kayıtlı olduğu oturumlar.</summary>
    [HttpGet("getMemberBookings/{memberId:int}")]
    [ProducesResponseType(typeof(IReadOnlyList<BookingDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<IReadOnlyList<BookingDto>> GetMemberBookings(int memberId) => Ok(service.GetMemberBookings(memberId));

    /// <summary>Üyeyi oturuma kaydeder. Örnek: {"sessionId":1,"memberId":3}. Oturum doluysa veya üye zaten kayıtlıysa 409.</summary>
    [HttpPost("createSessionBooking")]
    [ProducesResponseType(typeof(BookingDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<BookingDto> CreateBooking(BookingRequest request)
    {
        var booking = service.CreateBooking(request);
        return CreatedAtAction(nameof(GetSessionBookings), new { id = booking.SessionId }, booking);
    }

    /// <summary>Yanlış üye–oturum kaydını kaldırır. Yalnızca kayıt silinir; üye ve oturum korunur.</summary>
    [HttpDelete("deleteSessionBooking/{bookingId:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public IActionResult DeleteBooking(int bookingId)
    {
        service.DeleteBooking(bookingId);
        return NoContent();
    }
}
