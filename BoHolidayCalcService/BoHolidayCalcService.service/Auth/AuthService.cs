using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace BoHolidayCalcService.service.Auth;

public interface IAuthService
{
    Task<LoginResponse?> LoginAsync(LoginRequest request, CancellationToken ct = default);
    Task<UserDto?> GetUserAsync(Guid id, CancellationToken ct = default);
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
