namespace ClinicaAgendamentos.Domain;

public sealed class Patient
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Document { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}

public sealed class Professional
{
    public Guid Id { get; init; }
    public string Name { get; init; } = string.Empty;
    public string Specialty { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}

public sealed class Appointment
{
    public Guid Id { get; init; }
    public Guid PatientId { get; init; }
    public Guid ProfessionalId { get; init; }
    public DateTime StartsAt { get; init; }
    public DateTime EndsAt { get; init; }
    public DateTime CreatedAt { get; init; }
}

public sealed class AppUser
{
    public Guid Id { get; init; }
    public string Username { get; init; } = string.Empty;
    public string PasswordHash { get; init; } = string.Empty;
    public DateTime CreatedAt { get; init; }
}

public sealed class RefreshToken
{
    public Guid Id { get; init; }
    public Guid UserId { get; init; }
    public string Token { get; init; } = string.Empty;
    public DateTime ExpiresAt { get; init; }
    public DateTime CreatedAt { get; init; }
    public DateTime? RevokedAt { get; init; }
}
