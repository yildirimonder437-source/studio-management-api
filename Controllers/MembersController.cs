using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/members")]
[Produces("application/json")]
public class MembersController(MemberService service) : ControllerBase
{
    /// <summary>Üye listesi.</summary>
    [HttpGet("getMembers")]
    [ProducesResponseType(typeof(IReadOnlyList<MemberDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<MemberDto>> GetMembers()
    {
        return Ok(service.GetMembers());
    }

    /// <summary>Tek üye.</summary>
    [HttpGet("getMemberById/{id:int}")]
    [ProducesResponseType(typeof(MemberDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<MemberDto> GetById(int id)
    {
        return Ok(service.GetById(id));
    }

    /// <summary>Yeni üye. Boş veya 2 karakterden kısa ad 400 döner.</summary>
    [HttpPost("createMember")]
    [ProducesResponseType(typeof(MemberDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<MemberDto> Create(MemberRequest request)
    {
        var member = service.Create(request);
        return CreatedAtAction(nameof(GetById), new { id = member.Id }, member);
    }

    /// <summary>Üye adını günceller.</summary>
    [HttpPut("updateMember/{id:int}")]
    [ProducesResponseType(typeof(MemberDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<MemberDto> Update(int id, MemberRequest request)
    {
        return Ok(service.Update(id, request));
    }

    /// <summary>Seçilen üyeyi kimliğiyle siler (aynı adlı diğer üyeler etkilenmez). Başarılıysa 204 döner.</summary>
    [HttpDelete("deleteMember/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public IActionResult Delete(int id)
    {
        service.DeleteMember(id);
        return NoContent();
    }

    /// <summary>Üyenin kayıtlı olduğu ders türleri.</summary>
    [HttpGet("getMemberLessons/{id:int}")]
    [ProducesResponseType(typeof(MemberLessonsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<MemberLessonsDto> GetLessons(int id)
    {
        return Ok(service.GetLessons(id));
    }

    /// <summary>Üyenin ders türü kayıtlarını değiştirir. Örnek: {"lessonTypeIds":[1,3]}</summary>
    [HttpPut("updateMemberLessons/{id:int}")]
    [ProducesResponseType(typeof(MemberLessonsDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<MemberLessonsDto> UpdateLessons(int id, MemberLessonsRequest request)
    {
        return Ok(service.UpdateLessons(id, request));
    }

    /// <summary>Üyenin aylık aidat tanımı.</summary>
    [HttpGet("getMemberMonthlyFee/{id:int}")]
    [ProducesResponseType(typeof(MonthlyFeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<MonthlyFeeDto> GetMonthlyFee(int id)
    {
        return Ok(service.GetMonthlyFee(id));
    }

    /// <summary>Aylık aidat tanımını günceller. Örnek: {"monthlyFee":2200}</summary>
    [HttpPut("updateMemberMonthlyFee/{id:int}")]
    [ProducesResponseType(typeof(MonthlyFeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<MonthlyFeeDto> UpdateMonthlyFee(int id, MonthlyFeeRequest request)
    {
        return Ok(service.UpdateMonthlyFee(id, request));
    }

    /// <summary>Üyenin bir dönemdeki aidatı (period: yyyy-MM).</summary>
    [HttpGet("getMemberDue/{id:int}/{period}")]
    [ProducesResponseType(typeof(MembershipDueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<MembershipDueDto> GetDue(int id, string period)
    {
        return Ok(service.GetDue(id, period));
    }

    /// <summary>Dönem aidatını kaydeder. Örnek: {"amount":2200,"isPaid":true}</summary>
    [HttpPut("updateMemberDue/{id:int}/{period}")]
    [ProducesResponseType(typeof(MembershipDueDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<MembershipDueDto> UpdateDue(int id, string period, MembershipDueRequest request)
    {
        return Ok(service.UpdateDue(id, period, request));
    }
}
