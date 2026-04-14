using ClinicaAgendamentos.Application;
using ClinicaAgendamentos.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaAgendamentos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/patients")]
public sealed class PatientsController(PatientService patientService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Patient>> Create([FromBody] CreatePatientRequest request, CancellationToken ct)
    {
        try
        {
            var patient = await patientService.CreateAsync(request, ct);
            return CreatedAtAction(nameof(Create), new { id = patient.Id }, patient);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }
}
