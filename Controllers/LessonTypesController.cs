using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/lesson-types")]
[Produces("application/json")]
public class LessonTypesController(CatalogService service) : ControllerBase
{
    /// <summary>Ders türlerini kullanım sayılarıyla listeler.</summary>
    [HttpGet("getLessonTypes")]
    [ProducesResponseType(typeof(IReadOnlyList<LessonTypeDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<LessonTypeDto>> GetLessonTypes() => Ok(service.GetLessonTypes());

    /// <summary>Yeni ders türü. Örnek: {"name":"Hamak Yoga"}</summary>
    [HttpPost("createLessonType")]
    [ProducesResponseType(typeof(LessonTypeDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<LessonTypeDto> Create(LessonTypeRequest request)
    {
        var lessonType = service.CreateLessonType(request);
        return Created($"/api/lesson-types/getLessonTypes", lessonType);
    }

    /// <summary>Ders türü adını günceller.</summary>
    [HttpPut("updateLessonType/{id:int}")]
    [ProducesResponseType(typeof(LessonTypeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public ActionResult<LessonTypeDto> Update(int id, LessonTypeRequest request) => Ok(service.UpdateLessonType(id, request));

    /// <summary>Ders türünü siler. Oturumda veya üye ders kaydında kullanılıyorsa 409 Conflict döner.</summary>
    [HttpDelete("deleteLessonType/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.DeleteLessonType(id);
        return NoContent();
    }
}
