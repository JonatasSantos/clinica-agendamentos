using ClinicaAgendamentos.Domain;

namespace ClinicaAgendamentos.Application;

public sealed class PatientService(IPatientRepository patientRepository)
{
    public async Task<Patient> CreateAsync(CreatePatientRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Document))
        {
            throw new DomainException("Por favor, informe o nome e o documento do paciente.");
        }

        var patient = new Patient
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Document = request.Document.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        return await patientRepository.AddAsync(patient, ct);
    }
}

public sealed class ProfessionalService(IProfessionalRepository professionalRepository)
{
    public async Task<Professional> CreateAsync(CreateProfessionalRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Specialty))
        {
            throw new DomainException("Por favor, informe o nome e a especialidade do profissional.");
        }

        var professional = new Professional
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Specialty = request.Specialty.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        return await professionalRepository.AddAsync(professional, ct);
    }

    public Task<IReadOnlyList<Professional>> ListAsync(CancellationToken ct) =>
        professionalRepository.ListAsync(ct);

    public async Task<Professional> UpdateAsync(Guid id, UpdateProfessionalRequest request, CancellationToken ct)
    {
        var existing = await professionalRepository.GetByIdAsync(id, ct)
            ?? throw new DomainException("Profissional não encontrado.");

        if (string.IsNullOrWhiteSpace(request.Name) || string.IsNullOrWhiteSpace(request.Specialty))
        {
            throw new DomainException("Por favor, informe o nome e a especialidade do profissional.");
        }

        var professional = new Professional
        {
            Id = existing.Id,
            Name = request.Name.Trim(),
            Specialty = request.Specialty.Trim(),
            CreatedAt = existing.CreatedAt
        };

        return await professionalRepository.UpdateAsync(professional, ct);
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        var existing = await professionalRepository.GetByIdAsync(id, ct)
            ?? throw new DomainException("Profissional não encontrado.");

        _ = existing;
        await professionalRepository.DeleteAsync(id, ct);
    }
}

public sealed class AppointmentService(
    IAppointmentRepository appointmentRepository,
    IPatientRepository patientRepository,
    IProfessionalRepository professionalRepository,
    IAppointmentEventPublisher appointmentEventPublisher)
{
    private static readonly TimeZoneInfo BrasiliaTimeZone = TimeZoneInfo.FindSystemTimeZoneById("E. South America Standard Time");
    private static readonly TimeOnly StartHour = new(8, 0);
    private static readonly TimeOnly EndHour = new(18, 0);

    public async Task<Appointment> ScheduleAsync(CreateAppointmentRequest request, CancellationToken ct)
    {
        var patient = await patientRepository.GetByIdAsync(request.PatientId, ct)
            ?? throw new DomainException("O paciente selecionado não foi encontrado.");
        var professional = await professionalRepository.GetByIdAsync(request.ProfessionalId, ct)
            ?? throw new DomainException("O profissional selecionado não foi encontrado.");

        _ = patient;
        _ = professional;

        // Assume request.StartsAt is in UTC, convert to Brasilia for validation
        var startsAtBrasilia = TimeZoneInfo.ConvertTimeFromUtc(request.StartsAt, BrasiliaTimeZone);
        ValidateBusinessRules(startsAtBrasilia);
        var day = DateOnly.FromDateTime(startsAtBrasilia);

        if (await appointmentRepository.ProfessionalHasAppointmentAtTimeAsync(request.ProfessionalId, request.StartsAt, ct))
        {
            throw new DomainException("Este profissional já tem uma consulta agendada para este horário.");
        }

        if (await appointmentRepository.PatientHasProfessionalAppointmentInDayAsync(patient.Document, request.ProfessionalId, day, ct))
        {
            throw new DomainException("Você já tem uma consulta agendada com este profissional hoje.");
        }

        var appointment = new Appointment
        {
            Id = Guid.NewGuid(),
            PatientId = request.PatientId,
            ProfessionalId = request.ProfessionalId,
            StartsAt = DateTime.SpecifyKind(request.StartsAt, DateTimeKind.Utc),
            EndsAt = DateTime.SpecifyKind(request.StartsAt, DateTimeKind.Utc).AddMinutes(30),
            CreatedAt = DateTime.UtcNow
        };

        var createdAppointment = await appointmentRepository.AddAsync(appointment, ct);
        await appointmentEventPublisher.PublishCreatedAsync(createdAppointment, ct);
        return createdAppointment;
    }

    public Task<IReadOnlyList<AppointmentWithNames>> GetProfessionalAgendaAsync(Guid professionalId, DateOnly day, CancellationToken ct) =>
        appointmentRepository.ListProfessionalAgendaWithNamesAsync(professionalId, day, ct);

    public Task<IReadOnlyList<AppointmentWithNames>> ListAllAsync(CancellationToken ct) =>
        appointmentRepository.ListAllAsync(ct);

    private static void ValidateBusinessRules(DateTime startsAtBrasilia)
    {
        var dayOfWeek = startsAtBrasilia.DayOfWeek;
        if (dayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday)
        {
            throw new DomainException("As consultas só podem ser agendadas de segunda a sexta-feira.");
        }

        var time = TimeOnly.FromDateTime(startsAtBrasilia);
        if (time < StartHour || time >= EndHour)
        {
            throw new DomainException("As consultas devem ser agendadas entre 8:00 e 18:00.");
        }

        if (startsAtBrasilia.Minute is not (0 or 30) || startsAtBrasilia.Second != 0)
        {
            throw new DomainException("As consultas devem começar em horários que sejam múltiplos de 30 minutos (ex: 8:00, 8:30, 9:00).");
        }
    }
}

public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator,
    IRefreshTokenGenerator refreshTokenGenerator,
    IRefreshTokenRepository refreshTokenRepository)
{
    public async Task<AuthResponse> LoginAsync(LoginRequest request, CancellationToken ct)
    {
        var user = await userRepository.GetByUsernameAsync(request.Username, ct)
            ?? throw new DomainException("Usuário ou senha inválidos.");

        if (!passwordHasher.Verify(request.Password, user.PasswordHash))
        {
            throw new DomainException("Usuário ou senha inválidos.");
        }

        return await IssueTokensAsync(user, ct);
    }

    public async Task<AuthResponse> RefreshAsync(RefreshTokenRequest request, CancellationToken ct)
    {
        var currentToken = await refreshTokenRepository.GetByTokenAsync(request.RefreshToken, ct)
            ?? throw new DomainException("Refresh token inválido.");

        if (currentToken.RevokedAt is not null || currentToken.ExpiresAt <= DateTime.UtcNow)
        {
            throw new DomainException("Refresh token expirado ou revogado.");
        }

        var user = await userRepository.GetByIdAsync(currentToken.UserId, ct)
            ?? throw new DomainException("Usuário não encontrado.");

        await refreshTokenRepository.RevokeAsync(currentToken.Id, DateTime.UtcNow, ct);
        return await IssueTokensAsync(user, ct);
    }

    public async Task LogoutAsync(LogoutRequest request, CancellationToken ct)
    {
        var currentToken = await refreshTokenRepository.GetByTokenAsync(request.RefreshToken, ct);
        if (currentToken is null)
        {
            return;
        }

        if (currentToken.RevokedAt is null)
        {
            await refreshTokenRepository.RevokeAsync(currentToken.Id, DateTime.UtcNow, ct);
        }
    }

    private async Task<AuthResponse> IssueTokensAsync(AppUser user, CancellationToken ct)
    {
        var (accessToken, accessTokenExpiresAt) = jwtTokenGenerator.GenerateAccessToken(user);
        var (refreshToken, refreshTokenExpiresAt) = refreshTokenGenerator.Generate();

        await refreshTokenRepository.AddAsync(new RefreshToken
        {
            Id = Guid.NewGuid(),
            UserId = user.Id,
            Token = refreshToken,
            ExpiresAt = refreshTokenExpiresAt,
            CreatedAt = DateTime.UtcNow
        }, ct);

        return new AuthResponse(accessToken, accessTokenExpiresAt, refreshToken, refreshTokenExpiresAt);
    }
}
