using ClinicaAgendamentos.Application;
using ClinicaAgendamentos.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ClinicaAgendamentos.Api.Controllers;

[ApiController]
[Authorize]
[Route("api/appointments")]
public sealed class AppointmentsController(AppointmentService appointmentService) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<Appointment>> Schedule([FromBody] CreateAppointmentRequest request, CancellationToken ct)
    {
        try
        {
            var appointment = await appointmentService.ScheduleAsync(request, ct);
            return CreatedAtAction(nameof(Schedule), new { id = appointment.Id }, appointment);
        }
        catch (DomainException ex)
        {
            return BadRequest(new { message = ex.Message });
        }
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<AppointmentWithNames>>> GetAll(CancellationToken ct)
    {
        var appointments = await appointmentService.ListAllAsync(ct);
        return Ok(appointments);
    }
}
