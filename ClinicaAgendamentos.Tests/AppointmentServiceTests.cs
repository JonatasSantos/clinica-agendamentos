using ClinicaAgendamentos.Application;
using ClinicaAgendamentos.Domain;
using FluentAssertions;
using Xunit;

namespace ClinicaAgendamentos.Tests;

public sealed class AppointmentServiceTests
{
    [Fact]
    public async Task Should_Reject_Weekend_Appointment()
    {
        var service = BuildService();
        var saturday = new DateTime(2026, 4, 11, 10, 0, 0, DateTimeKind.Utc);

        var act = () => service.ScheduleAsync(new CreateAppointmentRequest(FakeData.PatientId, FakeData.ProfessionalId, saturday), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*segunda a sexta*");
    }

    [Fact]
    public async Task Should_Reject_When_Professional_Has_Conflict()
    {
        var repository = new FakeAppointmentRepository { HasConflict = true };
        var service = BuildService(repository);
        var valid = new DateTime(2026, 4, 10, 14, 0, 0, DateTimeKind.Utc); // 11:00 Brasilia

        var act = () => service.ScheduleAsync(new CreateAppointmentRequest(FakeData.PatientId, FakeData.ProfessionalId, valid), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>().WithMessage("*este horário*");
    }

    [Fact]
    public async Task Should_Create_Appointment_When_Available()
    {
        var repository = new FakeAppointmentRepository();
        var service = BuildService(repository);
        var valid = new DateTime(2026, 4, 10, 15, 30, 0, DateTimeKind.Utc); // 12:30 Brasilia

        var result = await service.ScheduleAsync(new CreateAppointmentRequest(FakeData.PatientId, FakeData.ProfessionalId, valid), CancellationToken.None);

        result.EndsAt.Should().Be(valid.AddMinutes(30));
        repository.Stored.Should().NotBeNull();
    }

    private static AppointmentService BuildService(FakeAppointmentRepository? repository = null)
    {
        return new AppointmentService(
            repository ?? new FakeAppointmentRepository(),
            new FakePatientRepository(),
            new FakeProfessionalRepository(),
            new FakeAppointmentEventPublisher());
    }

    private static class FakeData
    {
        public static readonly Guid PatientId = Guid.Parse("aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa");
        public static readonly Guid ProfessionalId = Guid.Parse("bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb");
    }

    private sealed class FakeAppointmentRepository : IAppointmentRepository
    {
        public bool HasConflict { get; init; }
        public Appointment? Stored { get; private set; }

        public Task<Appointment> AddAsync(Appointment appointment, CancellationToken ct)
        {
            Stored = appointment;
            return Task.FromResult(appointment);
        }

        public Task<bool> PatientHasProfessionalAppointmentInDayAsync(string patientDocument, Guid professionalId, DateOnly day, CancellationToken ct)
            => Task.FromResult(false);

        public Task<bool> ProfessionalHasAppointmentAtTimeAsync(Guid professionalId, DateTime startsAt, CancellationToken ct)
            => Task.FromResult(HasConflict);

        public Task<IReadOnlyList<AppointmentWithNames>> ListAllAsync(CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AppointmentWithNames>>([]);

        public Task<IReadOnlyList<AppointmentWithNames>> ListProfessionalAgendaWithNamesAsync(Guid professionalId, DateOnly day, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<AppointmentWithNames>>([]);
    }

    private sealed class FakePatientRepository : IPatientRepository
    {
        public Task<Patient> AddAsync(Patient patient, CancellationToken ct) => Task.FromResult(patient);

        public Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<Patient?>(new Patient { Id = FakeData.PatientId, Name = "Paciente", Document = "123", CreatedAt = DateTime.UtcNow });

        public Task<Patient?> GetByDocumentAsync(string document, CancellationToken ct) =>
            Task.FromResult<Patient?>(new Patient { Id = FakeData.PatientId, Name = "Paciente", Document = document, CreatedAt = DateTime.UtcNow });
    }

    private sealed class FakeProfessionalRepository : IProfessionalRepository
    {
        public Task<Professional> AddAsync(Professional professional, CancellationToken ct) => Task.FromResult(professional);

        public Task<Professional?> GetByIdAsync(Guid id, CancellationToken ct) =>
            Task.FromResult<Professional?>(new Professional { Id = FakeData.ProfessionalId, Name = "Profissional", Specialty = "Clínico", CreatedAt = DateTime.UtcNow });

        public Task<IReadOnlyList<Professional>> ListAsync(CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<Professional>>([]);

        public Task<Professional> UpdateAsync(Professional professional, CancellationToken ct) =>
            Task.FromResult(professional);

        public Task DeleteAsync(Guid id, CancellationToken ct) =>
            Task.CompletedTask;
    }

    private sealed class FakeAppointmentEventPublisher : IAppointmentEventPublisher
    {
        public Task PublishCreatedAsync(Appointment appointment, CancellationToken ct) => Task.CompletedTask;
    }
}
