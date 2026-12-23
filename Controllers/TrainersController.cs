using Microsoft.AspNetCore.Mvc;
using StudioManagement.DTOs;
using StudioManagement.Services;

namespace StudioManagement.Controllers;

[ApiController]
[Route("api/trainers")]
[Produces("application/json")]
public class TrainersController(CatalogService service) : ControllerBase
{
    /// <summary>Eğitmenleri saatlik ücret ve oturum sayısıyla listeler.</summary>
    [HttpGet("getTrainers")]
    [ProducesResponseType(typeof(IReadOnlyList<TrainerDto>), StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<TrainerDto>> GetTrainers() => Ok(service.GetTrainers());

    /// <summary>Yeni eğitmen ekler. Örnek: {"name":"Elif","hourlyFee":600}</summary>
    [HttpPost("createTrainer")]
    [ProducesResponseType(typeof(TrainerDto), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    public ActionResult<TrainerDto> Create(TrainerRequest request)
    {
        var trainer = service.CreateTrainer(request);
        return CreatedAtAction(nameof(GetFee), new { id = trainer.Id }, trainer);
    }

    /// <summary>Eğitmen adını ve saatlik ücretini günceller.</summary>
    [HttpPut("updateTrainer/{id:int}")]
    [ProducesResponseType(typeof(TrainerDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<TrainerDto> Update(int id, TrainerRequest request) => Ok(service.UpdateTrainer(id, request));

    /// <summary>Eğitmeni siler. Eğitmene atanmış oturum varsa 409 Conflict döner.</summary>
    [HttpDelete("deleteTrainer/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status409Conflict)]
    public IActionResult Delete(int id)
    {
        service.DeleteTrainer(id);
        return NoContent();
    }

    /// <summary>Eğitmenin saatlik ücreti.</summary>
    [HttpGet("getTrainerFee/{id:int}")]
    [ProducesResponseType(typeof(TrainerFeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<TrainerFeeDto> GetFee(int id) => Ok(service.GetTrainerFee(id));

    /// <summary>Eğitmen ücretini günceller. Örnek: {"hourlyFee":650}</summary>
    [HttpPut("updateTrainerFee/{id:int}")]
    [ProducesResponseType(typeof(TrainerFeeDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ProblemDetails), StatusCodes.Status404NotFound)]
    public ActionResult<TrainerFeeDto> UpdateFee(int id, TrainerFeeRequest request) => Ok(service.UpdateTrainerFee(id, request));
}
