using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Common;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BoHolidayCalcService.service.Auth;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserDto?> GetUserAsync(Guid id, CancellationToken ct = default);
    Task<List<UserDto>> GetUsersAsync(CancellationToken ct = default);
    Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default);
    Task DeleteUserAsync(Guid id, Guid currentUserId, CancellationToken ct = default);
    Task SeedDemoUsersAsync(CancellationToken ct = default);
}

public sealed class AuthService : IAuthService
{
    private readonly IUserRepository _users;
    private readonly PasswordHasher<UserEntity> _passwordHasher = new();
    private readonly JwtOptions _jwt;
    private readonly string _orgEmailDomain;

    public AuthService(IUserRepository users, IOptions<JwtOptions> jwt, string? orgEmailDomain = null)
    {
        _users = users;
        _jwt = jwt.Value;
        _orgEmailDomain = orgEmailDomain ?? "businessesbjerg.com";
    }

    public async Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var user = await _users.GetByEmailAsync(email, ct);
        if (user is null || !user.IsActive)
        {
            return null;
        }

        var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            return null;
        }

        return new LoginResponse(CreateToken(user), UserDtoMapper.ToDto(user));
    }

    public async Task<UserDto?> GetUserAsync(Guid id, CancellationToken ct = default)
    {
        var user = await _users.GetByIdAsync(id, ct);
        return user is null ? null : UserDtoMapper.ToDto(user);
    }

    public async Task<List<UserDto>> GetUsersAsync(CancellationToken ct = default)
    {
        var users = await _users.GetAllAsync(ct);
        return users
            .OrderBy(u => u.Role)
            .ThenBy(u => u.Email)
            .Select(UserDtoMapper.ToDto)
            .ToList();
    }

    public async Task<UserDto> CreateUserAsync(CreateUserRequest request, CancellationToken ct = default)
    {
        var email = request.Email.Trim().ToLowerInvariant();
        var displayName = (request.DisplayName ?? string.Empty).Trim();
        var role = (request.Role ?? string.Empty).Trim();
        var password = request.Password ?? string.Empty;

        if (string.IsNullOrWhiteSpace(email) || !email.EndsWith($"@{_orgEmailDomain}", StringComparison.OrdinalIgnoreCase))
        {
            throw new AppErrorException(400, $"Email must end with @{_orgEmailDomain}.");
        }

        if (string.IsNullOrWhiteSpace(displayName))
        {
            throw new AppErrorException(400, "Display name is required.");
        }

        if (string.IsNullOrWhiteSpace(password) || password.Length < 8)
        {
            throw new AppErrorException(400, "Password must be at least 8 characters.");
        }

        if (!IsAllowedRole(role))
        {
            throw new AppErrorException(400, "Role must be Employee, Accountant, or SystemOwner.");
        }

        var existing = await _users.GetByEmailAsync(email, ct);
        if (existing is not null)
        {
            throw new AppErrorException(409, $"User with email '{email}' already exists.");
        }

        if (role is UserRoles.Accountant or UserRoles.SystemOwner)
        {
            var users = await _users.GetAllAsync(ct);
            if (users.Any(u => u.IsActive && string.Equals(u.Role, role, StringComparison.Ordinal)))
            {
                throw new AppErrorException(409, $"An active {role} user already exists.");
            }
        }

        var user = new UserEntity
        {
            Id = Guid.NewGuid(),
            Email = email,
            DisplayName = displayName,
            Role = role,
            EmployeeId = request.EmployeeId,
            IsActive = true
        };
        user.PasswordHash = _passwordHasher.HashPassword(user, password);

        try
        {
            await _users.InsertAsync(user, ct);
        }
        catch (Exception ex) when (IsUniqueViolation(ex))
        {
            // Handles race conditions / DB uniqueness (email or single active accountant/owner).
            if (role is UserRoles.Accountant or UserRoles.SystemOwner)
            {
                var users = await _users.GetAllAsync(ct);
                if (users.Any(u => u.IsActive && string.Equals(u.Role, role, StringComparison.Ordinal)))
                {
                    throw new AppErrorException(409, $"An active {role} user already exists.");
                }
            }
            throw new AppErrorException(409, "User could not be created because a uniqueness constraint was violated.");
        }

        return UserDtoMapper.ToDto(user);
    }

    public async Task DeleteUserAsync(Guid id, Guid currentUserId, CancellationToken ct = default)
    {
        if (id == currentUserId)
        {
            throw new AppErrorException(400, "Du kan ikke slette din egen bruger.");
        }

        var user = await _users.GetByIdAsync(id, ct);
        if (user is null)
        {
            throw new AppErrorException(404, "Brugeren blev ikke fundet.");
        }

        if (user.IsActive && user.Role == UserRoles.SystemOwner)
        {
            var users = await _users.GetAllAsync(ct);
            var activeOwners = users.Count(u => u.IsActive && u.Role == UserRoles.SystemOwner);
            if (activeOwners <= 1)
            {
                throw new AppErrorException(409, "Den sidste aktive systemejer kan ikke slettes.");
            }
        }

        await _users.DeleteAsync(id, ct);
    }

    private static bool IsAllowedRole(string role) =>
        role is UserRoles.Employee or UserRoles.Accountant or UserRoles.SystemOwner;

    private static bool IsUniqueViolation(Exception ex)
    {
        // Npgsql/Postgres unique violation (23505) or generic unique constraint message.
        var typeName = ex.GetType().Name;
        if (typeName.Contains("PostgresException", StringComparison.Ordinal) && ex.Message.Contains("23505", StringComparison.Ordinal))
        {
            return true;
        }

        if (ex.Message.Contains("23505", StringComparison.Ordinal) ||
            ex.Message.Contains("duplicate key", StringComparison.OrdinalIgnoreCase) ||
            ex.Message.Contains("unique constraint", StringComparison.OrdinalIgnoreCase))
        {
            return true;
        }

        // Npgsql exposes SqlState property; check via reflection to avoid hard dependency here.
        var sqlState = ex.GetType().GetProperty("SqlState")?.GetValue(ex) as string;
        return string.Equals(sqlState, "23505", StringComparison.Ordinal);
    }

    public async Task SeedDemoUsersAsync(CancellationToken ct = default)
    {
        var seedUsers = new (string Email, string DisplayName, string Role)[]
        {
            ($"owner@{_orgEmailDomain}", "System Owner", UserRoles.SystemOwner),
            ($"accountant@{_orgEmailDomain}", "Accountant", UserRoles.Accountant),
            ($"employee@{_orgEmailDomain}", "Employee", UserRoles.Employee),
            ($"employee2@{_orgEmailDomain}", "Employee 2", UserRoles.Employee),
            ($"employee3@{_orgEmailDomain}", "Employee 3", UserRoles.Employee)
        };

        foreach (var (email, displayName, role) in seedUsers)
        {
            if (await _users.GetByEmailAsync(email, ct) is not null)
            {
                continue;
            }

            var user = new UserEntity
            {
                Id = Guid.NewGuid(),
                Email = email,
                DisplayName = displayName,
                Role = role,
                IsActive = true,
                PasswordHash = string.Empty
            };
            user.PasswordHash = _passwordHasher.HashPassword(user, "ChangeMe123!");
            await _users.InsertAsync(user, ct);
        }
    }

    private string CreateToken(UserEntity user)
    {
        var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_jwt.Key));
        var credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        Claim[] claims =
        [
            new(JwtRegisteredClaimNames.Sub, user.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, user.Email),
            new(ClaimTypes.Name, user.DisplayName),
            new(ClaimTypes.Role, user.Role)
        ];

        var token = new JwtSecurityToken(
            issuer: _jwt.Issuer,
            audience: _jwt.Audience,
            claims: claims,
            expires: DateTime.UtcNow.AddMinutes(_jwt.ExpiresInMinutes),
            signingCredentials: credentials);

        return new JwtSecurityTokenHandler().WriteToken(token);
    }
}
