using ClinicaAgendamentos.Application;
using ClinicaAgendamentos.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace ClinicaAgendamentos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/professionals")]
public sealed class ProfessionalsController(ProfessionalService professionalService, AppointmentService appointmentService) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<Professional>>> List(CancellationToken ct)
    {
        var professionals = await professionalService.ListAsync(ct);
        return Ok(professionals);
    }

    [HttpPost]
    public async Task<ActionResult<Professional>> Create([FromBody] CreateProfessionalRequest request, CancellationToken ct)
    {
        try
        {
            var professional = await professionalService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(Create), new { id = professional.Id }, professional);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpPut("{professionalId:guid}")]
    public async Task<ActionResult<Professional>> Update([FromRoute] Guid professionalId, [FromBody] UpdateProfessionalRequest request, CancellationToken ct)
    {
        try
        {
            var professional = await professionalService.UpdateAsync(professionalId, request, ct);
            return Ok(professional);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpDelete("{professionalId:guid}")]
    public async Task<IActionResult> Delete([FromRoute] Guid professionalId, CancellationToken ct)
    {
        try
        {
            await professionalService.DeleteAsync(professionalId, ct);
            return NoContent();
        }
        catch (PostgresException ex) when (ex.SqlState == "23503")
        {
            return BadRequest(new { message = "Não é possível excluir esse profissional porque existem consultas agendadas para ele. Remova os agendamentos antes de excluir." });
        }
        catch (DomainException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet("{professionalId:guid}/agenda")]
    public async Task<ActionResult<IReadOnlyList<AppointmentWithNames>>> Agenda([FromRoute] Guid professionalId, [FromQuery] DateOnly day, CancellationToken ct)
    {
        var appointments = await appointmentService.GetProfessionalAgendaAsync(professionalId, day, ct);
        return Ok(appointments);
    }
}
