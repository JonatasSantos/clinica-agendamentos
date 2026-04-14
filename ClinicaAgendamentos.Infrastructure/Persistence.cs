using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using ClinicaAgendamentos.Application;
using ClinicaAgendamentos.Domain;
using Dapper;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Microsoft.IdentityModel.Tokens;
using Npgsql;

namespace ClinicaAgendamentos.Infrastructure;

public sealed class DbConnectionFactory(IConfiguration configuration)
{
    public IDbConnection Create() => new NpgsqlConnection(configuration.GetConnectionString("DefaultConnection"));
}

public sealed class PatientRepository(DbConnectionFactory factory) : IPatientRepository
{
    public async Task<Patient> AddAsync(Patient patient, CancellationToken ct)
    {
        const string sql = """
            insert into patients (id, name, document, created_at)
            values (@Id, @Name, @Document, @CreatedAt);
            """;
        using var conn = factory.Create();
        await conn.ExecuteAsync(new CommandDefinition(sql, patient, cancellationToken: ct));
        return patient;
    }

    public async Task<Patient?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        const string sql = "select id, name, document, created_at as CreatedAt from patients where id = @id";
        using var conn = factory.Create();
        return await conn.QuerySingleOrDefaultAsync<Patient>(new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }

    public async Task<Patient?> GetByDocumentAsync(string document, CancellationToken ct)
    {
        const string sql = "select id, name, document, created_at as CreatedAt from patients where document = @document";
        using var conn = factory.Create();
        return await conn.QuerySingleOrDefaultAsync<Patient>(new CommandDefinition(sql, new { document }, cancellationToken: ct));
    }
}

public sealed class ProfessionalRepository(DbConnectionFactory factory) : IProfessionalRepository
{
    public async Task<Professional> AddAsync(Professional professional, CancellationToken ct)
    {
        const string sql = """
            insert into professionals (id, name, specialty, created_at)
            values (@Id, @Name, @Specialty, @CreatedAt);
            """;
        using var conn = factory.Create();
        await conn.ExecuteAsync(new CommandDefinition(sql, professional, cancellationToken: ct));
        return professional;
    }

    public async Task<Professional?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        const string sql = "select id, name, specialty, created_at as CreatedAt from professionals where id = @id";
        using var conn = factory.Create();
        return await conn.QuerySingleOrDefaultAsync<Professional>(new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }

    public async Task<IReadOnlyList<Professional>> ListAsync(CancellationToken ct)
    {
        const string sql = "select id, name, specialty, created_at as CreatedAt from professionals order by name";
        using var conn = factory.Create();
        var rows = await conn.QueryAsync<Professional>(new CommandDefinition(sql, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<Professional> UpdateAsync(Professional professional, CancellationToken ct)
    {
        const string sql = """
            update professionals
            set name = @Name,
                specialty = @Specialty
            where id = @Id;
            """;
        using var conn = factory.Create();
        await conn.ExecuteAsync(new CommandDefinition(sql, professional, cancellationToken: ct));
        return professional;
    }

    public async Task DeleteAsync(Guid id, CancellationToken ct)
    {
        const string sql = "delete from professionals where id = @id";
        using var conn = factory.Create();
        await conn.ExecuteAsync(new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }
}

public sealed class AppointmentRepository(DbConnectionFactory factory) : IAppointmentRepository
{
    public async Task<Appointment> AddAsync(Appointment appointment, CancellationToken ct)
    {
        const string sql = """
            insert into appointments (id, patient_id, professional_id, starts_at, ends_at, created_at)
            values (@Id, @PatientId, @ProfessionalId, @StartsAt, @EndsAt, @CreatedAt);
            """;
        using var conn = factory.Create();
        await conn.ExecuteAsync(new CommandDefinition(sql, appointment, cancellationToken: ct));
        return appointment;
    }

    public async Task<bool> ProfessionalHasAppointmentAtTimeAsync(Guid professionalId, DateTime startsAt, CancellationToken ct)
    {
        const string sql = "select count(1) from appointments where professional_id = @professionalId and starts_at = @startsAt";
        using var conn = factory.Create();
        var count = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new { professionalId, startsAt }, cancellationToken: ct));
        return count > 0;
    }

    public async Task<bool> PatientHasProfessionalAppointmentInDayAsync(string patientDocument, Guid professionalId, DateOnly day, CancellationToken ct)
    {
        const string sql = """
            select count(1)
            from appointments a
            join patients p on a.patient_id = p.id
            where p.document = @patientDocument
              and a.professional_id = @professionalId
              and a.starts_at::date = @day;
            """;
        using var conn = factory.Create();
        var count = await conn.ExecuteScalarAsync<int>(new CommandDefinition(sql, new
        {
            patientDocument,
            professionalId,
            day = day.ToDateTime(TimeOnly.MinValue)
        }, cancellationToken: ct));
        return count > 0;
    }

    public async Task<IReadOnlyList<AppointmentWithNames>> ListAllAsync(CancellationToken ct)
    {
        const string sql = """
            select a.id, p.name as PatientName, pr.name as ProfessionalName, a.starts_at as StartsAt, a.ends_at as EndsAt, a.created_at as CreatedAt
            from appointments a
            join patients p on a.patient_id = p.id
            join professionals pr on a.professional_id = pr.id
            order by a.starts_at desc;
            """;
        using var conn = factory.Create();
        var rows = await conn.QueryAsync<AppointmentWithNames>(new CommandDefinition(sql, cancellationToken: ct));
        return rows.ToList();
    }

    public async Task<IReadOnlyList<AppointmentWithNames>> ListProfessionalAgendaWithNamesAsync(Guid professionalId, DateOnly day, CancellationToken ct)
    {
        const string sql = """
            select a.id, p.name as PatientName, pr.name as ProfessionalName, a.starts_at as StartsAt, a.ends_at as EndsAt, a.created_at as CreatedAt
            from appointments a
            join patients p on a.patient_id = p.id
            join professionals pr on a.professional_id = pr.id
            where a.professional_id = @professionalId and a.starts_at::date = @day
            order by a.starts_at;
            """;
        using var conn = factory.Create();
        var rows = await conn.QueryAsync<AppointmentWithNames>(new CommandDefinition(sql, new
        {
            professionalId,
            day = day.ToDateTime(TimeOnly.MinValue)
        }, cancellationToken: ct));
        return rows.ToList();
    }
}

public sealed class UserRepository(DbConnectionFactory factory) : IUserRepository
{
    public async Task<AppUser?> GetByUsernameAsync(string username, CancellationToken ct)
    {
        const string sql = "select id, username, password_hash as PasswordHash, created_at as CreatedAt from users where username = @username";
        using var conn = factory.Create();
        return await conn.QuerySingleOrDefaultAsync<AppUser>(new CommandDefinition(sql, new { username }, cancellationToken: ct));
    }

    public async Task<AppUser?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        const string sql = "select id, username, password_hash as PasswordHash, created_at as CreatedAt from users where id = @id";
        using var conn = factory.Create();
        return await conn.QuerySingleOrDefaultAsync<AppUser>(new CommandDefinition(sql, new { id }, cancellationToken: ct));
    }
}

public sealed class RefreshTokenRepository(DbConnectionFactory factory) : IRefreshTokenRepository
{
    public async Task<RefreshToken> AddAsync(RefreshToken refreshToken, CancellationToken ct)
    {
        const string sql = """
            insert into refresh_tokens (id, user_id, token, expires_at, created_at, revoked_at)
            values (@Id, @UserId, @Token, @ExpiresAt, @CreatedAt, @RevokedAt);
            """;
        using var conn = factory.Create();
        await conn.ExecuteAsync(new CommandDefinition(sql, refreshToken, cancellationToken: ct));
        return refreshToken;
    }

    public async Task<RefreshToken?> GetByTokenAsync(string token, CancellationToken ct)
    {
        const string sql = """
            select id, user_id as UserId, token, expires_at as ExpiresAt, created_at as CreatedAt, revoked_at as RevokedAt
            from refresh_tokens
            where token = @token;
            """;
        using var conn = factory.Create();
        return await conn.QuerySingleOrDefaultAsync<RefreshToken>(new CommandDefinition(sql, new { token }, cancellationToken: ct));
    }

    public async Task RevokeAsync(Guid id, DateTime revokedAt, CancellationToken ct)
    {
        const string sql = "update refresh_tokens set revoked_at = @revokedAt where id = @id";
        using var conn = factory.Create();
        await conn.ExecuteAsync(new CommandDefinition(sql, new { id, revokedAt }, cancellationToken: ct));
    }
}

public sealed class Sha256PasswordHasher : IPasswordHasher
{
    public string Hash(string password)
    {
        var bytes = SHA256.HashData(Encoding.UTF8.GetBytes(password));
        return Convert.ToHexString(bytes);
    }

    public bool Verify(string password, string hash) =>
        Hash(password).Equals(hash, StringComparison.OrdinalIgnoreCase);
}

public sealed class JwtTokenGenerator(IConfiguration configuration) : IJwtTokenGenerator
{
    public (string Token, DateTime ExpiresAt) GenerateAccessToken(AppUser user)
    {
        var issuer = configuration["Jwt:Issuer"]!;
        var audience = configuration["Jwt:Audience"]!;
        var expiresMinutes = int.Parse(configuration["Jwt:AccessTokenExpiresMinutes"]!);
        var key = configuration["Jwt:Key"]!;

        var expiresAt = DateTime.UtcNow.AddMinutes(expiresMinutes);
        var tokenDescriptor = new SecurityTokenDescriptor
        {
            Issuer = issuer,
            Audience = audience,
            Expires = expiresAt,
            Subject = new ClaimsIdentity([
                new Claim(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
                new Claim(JwtRegisteredClaimNames.UniqueName, user.Username)
            ]),
            SigningCredentials = new SigningCredentials(new SymmetricSecurityKey(Encoding.UTF8.GetBytes(key)), SecurityAlgorithms.HmacSha256)
        };

        var handler = new JwtSecurityTokenHandler();
        var token = handler.CreateToken(tokenDescriptor);
        return (handler.WriteToken(token), expiresAt);
    }
}

public sealed class RefreshTokenGenerator(IConfiguration configuration) : IRefreshTokenGenerator
{
    public (string Token, DateTime ExpiresAt) Generate()
    {
        var expiresDays = int.Parse(configuration["Jwt:RefreshTokenExpiresDays"] ?? "7");
        var tokenBytes = RandomNumberGenerator.GetBytes(64);
        var token = Convert.ToBase64String(tokenBytes);
        return (token, DateTime.UtcNow.AddDays(expiresDays));
    }
}

public sealed class MockAppointmentEventPublisher(ILogger<MockAppointmentEventPublisher> logger) : IAppointmentEventPublisher
{
    public Task PublishCreatedAsync(Appointment appointment, CancellationToken ct)
    {
        logger.LogInformation(
            "Mock Service Bus publish: AppointmentCreated AppointmentId={AppointmentId} ProfessionalId={ProfessionalId} PatientId={PatientId}",
            appointment.Id,
            appointment.ProfessionalId,
            appointment.PatientId);

        return Task.CompletedTask;
    }
}
