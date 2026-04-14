using ClinicaAgendamentos.Domain;

namespace ClinicaAgendamentos.Application;

public sealed record CreatePatientRequest(string Name, string Document);
public sealed record CreateProfessionalRequest(string Name, string Specialty);
public sealed record UpdateProfessionalRequest(string Name, string Specialty);
public sealed record CreateAppointmentRequest(Guid PatientId, Guid ProfessionalId, DateTime StartsAt);
public sealed record LoginRequest(string Username, string Password);
public sealed record RefreshTokenRequest(string RefreshToken);
public sealed record LogoutRequest(string RefreshToken);
public sealed record AuthResponse(string AccessToken, DateTime AccessTokenExpiresAt, string RefreshToken, DateTime RefreshTokenExpiresAt);

public sealed record AppointmentWithNames(
    Guid Id,
    string PatientName,
    string ProfessionalName,
    DateTime StartsAt,
    DateTime EndsAt,
    DateTime CreatedAt
);

public interface IPatientRepository
{
    Task<Patient> AddAsync(Patient patient, CancellationToken ct);
    Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<Patient?> GetByDocumentAsync(string document, CancellationToken ct);
}

public interface IProfessionalRepository
{
    Task<Professional> AddAsync(Professional professional, CancellationToken ct);
    Task<Professional?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<IReadOnlyList<Professional>> ListAsync(CancellationToken ct);
    Task<Professional> UpdateAsync(Professional professional, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public interface IAppointmentRepository
{
    Task<Appointment> AddAsync(Appointment appointment, CancellationToken ct);
    Task<bool> ProfessionalHasAppointmentAtTimeAsync(Guid professionalId, DateTime startsAt, CancellationToken ct);
    Task<bool> PatientHasProfessionalAppointmentInDayAsync(string patientDocument, Guid professionalId, DateOnly day, CancellationToken ct);
    Task<IReadOnlyList<AppointmentWithNames>> ListAllAsync(CancellationToken ct);
    Task<IReadOnlyList<AppointmentWithNames>> ListProfessionalAgendaWithNamesAsync(Guid professionalId, DateOnly day, CancellationToken ct);
}

public interface IAppointmentEventPublisher
{
    Task PublishCreatedAsync(Appointment appointment, CancellationToken ct);
}

public interface IUserRepository
{
    Task<AppUser?> GetByUsernameAsync(string username, CancellationToken ct);
    Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct);
}

public interface IRefreshTokenRepository
{
    Task<RefreshToken> AddAsync(RefreshToken refreshToken, CancellationToken ct);
    Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken ct);
    Task RevokeAsync(Guid id, DateTime revokedAt, CancellationToken ct);
}

public interface IPasswordHasher
{
    string Hash(string password);
    bool Verify(string password, string hash);
}

public interface IJwtTokenGenerator
{
    (string Token, DateTime ExpiresAt) GenerateAccessToken(AppUser user);
}

public interface IRefreshTokenGenerator
{
    (string Token, DateTime ExpiresAt) Generate();
}
