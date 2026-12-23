using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

// Controller yalnızca HTTP isteğini alır ve uygun durum kodunu döndürür; iş kuralı CatalogService'tedir.
[ApiController]
[Route("api/rooms")]
[Produces("application/json")]
public class RoomsController(CatalogService service) : ControllerBase
{
    /// <summary>Salonları kapasite ve bağlı oturum sayısıyla listeler.</summary>
    [HttpGet("getRooms")]
    [ProducesResponseType(typeof(IReadOnlyList<RoomDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<RoomDto>> GetRooms() => Ok(service.GetRooms());

    /// <summary>Tek salon.</summary>
    [HttpGet("getRoomById/{id:int}")]
    [ProducesResponseType(typeof(RoomDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<RoomDto> GetById(int id) => Ok(service.GetRoomById(id));

    /// <summary>Yeni salon ekler. Örnek: {"name":"Salon 4","capacity":10}</summary>
    [HttpPost("createRoom")]
    [ProducesResponseType(typeof(RoomDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<RoomDto> Create(RoomRequest request)
    {
        var room = service.CreateRoom(request);
        return CreatedAtAction(nameof(GetById), new { id = room.Id }, room);
    }

    /// <summary>Salon adını ve kapasitesini günceller.</summary>
    [HttpPut("updateRoom/{id:int}")]
    [ProducesResponseType(typeof(RoomDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<RoomDto> Update(int id, RoomRequest request) => Ok(service.UpdateRoom(id, request));

    /// <summary>Salonu siler. Salona bağlı oturum varsa 409 Conflict döner ve silme yapılmaz.</summary>
    [HttpDelete("deleteRoom/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.DeleteRoom(id);
        return NoContent();
    }

    /// <summary>Salondaki tüm oturumları başka salona taşır (salonu silmeden önce). Örnek: {"targetRoomId":2}</summary>
    [HttpPut("moveRoomSessions/{id:int}")]
    [ProducesResponseType(typeof(MoveSessionsResultDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<MoveSessionsResultDto> MoveSessions(int id, MoveSessionsRequest request)
        => Ok(service.MoveRoomSessions(id, request));
}
