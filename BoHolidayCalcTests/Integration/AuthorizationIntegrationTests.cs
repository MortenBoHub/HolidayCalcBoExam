using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using BoHolidayCalcRepo.repo.Entities;
using BoHolidayCalcRepo.repo.Repositories;
using BoHolidayCalcService.service.Auth;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace BoHolidayCalcTests.Integration;

[Trait("Category", "Integration")]
public sealed class AuthorizationIntegrationTests : IClassFixture<AuthorizationIntegrationTests.ApiFactory>
{
    private readonly ApiFactory _factory;

    public AuthorizationIntegrationTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task ProtectedEndpoints_RequireAuthentication()
    {
        using var client = _factory.CreateClient();

        var balance = await client.GetAsync("/balance");
        var pendingTransfers = await client.GetAsync("/transfers/pending");
        var adminExpire = await client.PostAsync("/admin/expire", null);

        Assert.Equal(HttpStatusCode.Unauthorized, balance.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, pendingTransfers.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, adminExpire.StatusCode);
    }

    [Fact]
    public async Task Employee_CannotAccessAccountantEndpoints_ButAccountantCan()
    {
        using var client = _factory.CreateClient();
        var (employeeToken, _) = await LoginAsync(client, "employee@businessesbjerg.com", "ChangeMe123!");
        var (accountantToken, _) = await LoginAsync(client, "accountant@businessesbjerg.com", "ChangeMe123!");

        var asEmployee = await GetAsync(client, "/transfers/pending", employeeToken);
        var asAccountant = await GetAsync(client, "/transfers/pending", accountantToken);

        Assert.Equal(HttpStatusCode.Forbidden, asEmployee.StatusCode);
        Assert.Equal(HttpStatusCode.OK, asAccountant.StatusCode);
    }

    [Fact]
    public async Task Employee_CannotReadOtherEmployeeBalance_OrApprove()
    {
        using var client = _factory.CreateClient();
        var (employeeToken, _) = await LoginAsync(client, "employee@businessesbjerg.com", "ChangeMe123!");
        var (accountantToken, _) = await LoginAsync(client, "accountant@businessesbjerg.com", "ChangeMe123!");

        var employeesRes = await GetAsync(client, "/employees", accountantToken);
        employeesRes.EnsureSuccessStatusCode();
        var employees = await employeesRes.Content.ReadFromJsonAsync<List<EmployeeDto>>(JsonOptions);
        Assert.NotNull(employees);
        var other = employees!.First(e => !string.Equals(e.OrgEmail, "employee@businessesbjerg.com", StringComparison.OrdinalIgnoreCase));

        var readOtherBalance = await GetAsync(client, $"/employees/{other.Id}/balance", employeeToken);
        var approveAsEmployee = await PostJsonAsync(client, $"/requests/{Guid.NewGuid()}/approve", employeeToken, new { note = "nope" });
        var readOtherBalanceAsAccountant = await GetAsync(client, $"/employees/{other.Id}/balance", accountantToken);

        Assert.Equal(HttpStatusCode.Forbidden, readOtherBalance.StatusCode);
        Assert.Equal(HttpStatusCode.Forbidden, approveAsEmployee.StatusCode);
        Assert.Equal(HttpStatusCode.OK, readOtherBalanceAsAccountant.StatusCode);
    }

    [Fact]
    public async Task Login_ReturnsRoleAndToken_ForSeededUsers()
    {
        using var client = _factory.CreateClient();
        var (token, role) = await LoginAsync(client, "owner@businessesbjerg.com", "ChangeMe123!");

        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal("SystemOwner", role);
    }

    [Fact]
    public async Task OnlyOneActiveAccountantAndOwner_AreAllowed()
    {
        var connectionString = ResolveConnectionString();
        var repo = new UserRepository(connectionString);
        var users = await repo.GetAllAsync();

        var activeAccountants = users.Count(u => u.IsActive && u.Role == UserRoles.Accountant);
        var activeOwners = users.Count(u => u.IsActive && u.Role == UserRoles.SystemOwner);

        Assert.Equal(1, activeAccountants);
        Assert.Equal(1, activeOwners);

        // DB-level constraint: a second active accountant must be rejected.
        var ex = await Assert.ThrowsAnyAsync<Exception>(async () =>
            await repo.InsertAsync(new UserEntity
            {
                Id = Guid.NewGuid(),
                Email = $"extra-accountant-{Guid.NewGuid():N}@businessesbjerg.com",
                PasswordHash = "not-used",
                DisplayName = "Extra Accountant",
                Role = UserRoles.Accountant,
                EmployeeId = null,
                IsActive = true
            }));

        Assert.NotNull(ex);
    }

    [Fact]
    public async Task Owner_CanCreateUser_AndCreatedUserCanLogin_ButEmployeeCannotCreate()
    {
        using var client = _factory.CreateClient();
        var (ownerToken, _) = await LoginAsync(client, "owner@businessesbjerg.com", "ChangeMe123!");
        var (employeeToken, _) = await LoginAsync(client, "employee@businessesbjerg.com", "ChangeMe123!");

        var email = $"new-user-{Guid.NewGuid():N}@businessesbjerg.com";
        var createBody = new
        {
            email,
            displayName = "Test Bruger",
            password = "ChangeMe123!",
            role = "Employee",
            employeeId = (Guid?)null
        };

        var asEmployee = await PostJsonAsync(client, "/users", employeeToken, createBody);
        Assert.Equal(HttpStatusCode.Forbidden, asEmployee.StatusCode);

        var asOwner = await PostJsonAsync(client, "/users", ownerToken, createBody);
        Assert.Equal(HttpStatusCode.Created, asOwner.StatusCode);

        var created = await asOwner.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
        Assert.NotNull(created);
        Assert.Equal(email, created!.Email);
        Assert.Equal("Employee", created.Role);

        var (token, role) = await LoginAsync(client, email, "ChangeMe123!");
        Assert.False(string.IsNullOrWhiteSpace(token));
        Assert.Equal("Employee", role);
    }

    [Fact]
    public async Task Owner_CreateUser_RejectsDuplicateEmail_AndInvalidRole()
    {
        using var client = _factory.CreateClient();
        var (ownerToken, _) = await LoginAsync(client, "owner@businessesbjerg.com", "ChangeMe123!");

        var duplicate = await PostJsonAsync(client, "/users", ownerToken, new
        {
            email = "employee@businessesbjerg.com",
            displayName = "Dup",
            password = "ChangeMe123!",
            role = "Employee",
            employeeId = (Guid?)null
        });

        var invalidRole = await PostJsonAsync(client, "/users", ownerToken, new
        {
            email = $"bad-role-{Guid.NewGuid():N}@businessesbjerg.com",
            displayName = "Bad Role",
            password = "ChangeMe123!",
            role = "Manager",
            employeeId = (Guid?)null
        });

        Assert.Equal(HttpStatusCode.Conflict, duplicate.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, invalidRole.StatusCode);
    }

    [Fact]
    public async Task Owner_CanDeleteUser_ButCannotDeleteSelf_AndEmployeeCannotDelete()
    {
        using var client = _factory.CreateClient();
        var (ownerToken, _) = await LoginAsync(client, "owner@businessesbjerg.com", "ChangeMe123!");
        var (employeeToken, _) = await LoginAsync(client, "employee@businessesbjerg.com", "ChangeMe123!");

        var email = $"delete-me-{Guid.NewGuid():N}@businessesbjerg.com";
        var createRes = await PostJsonAsync(client, "/users", ownerToken, new
        {
            email,
            displayName = "Delete Me",
            password = "ChangeMe123!",
            role = "Employee",
            employeeId = (Guid?)null
        });
        Assert.Equal(HttpStatusCode.Created, createRes.StatusCode);
        var created = await createRes.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
        Assert.NotNull(created);

        var asEmployee = await DeleteAsync(client, $"/users/{created!.Id}", employeeToken);
        Assert.Equal(HttpStatusCode.Forbidden, asEmployee.StatusCode);

        var asOwner = await DeleteAsync(client, $"/users/{created.Id}", ownerToken);
        Assert.Equal(HttpStatusCode.NoContent, asOwner.StatusCode);

        var usersRes = await GetAsync(client, "/users", ownerToken);
        usersRes.EnsureSuccessStatusCode();
        var users = await usersRes.Content.ReadFromJsonAsync<List<UserDto>>(JsonOptions);
        Assert.NotNull(users);
        Assert.DoesNotContain(users!, u => u.Id == created.Id);

        // Owner cannot delete self
        var meRes = await GetAsync(client, "/auth/me", ownerToken);
        meRes.EnsureSuccessStatusCode();
        var me = await meRes.Content.ReadFromJsonAsync<UserDto>(JsonOptions);
        Assert.NotNull(me);
        var deleteSelf = await DeleteAsync(client, $"/users/{me!.Id}", ownerToken);
        Assert.Equal(HttpStatusCode.BadRequest, deleteSelf.StatusCode);
    }

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web) { PropertyNameCaseInsensitive = true };

    private static async Task<(string token, string role)> LoginAsync(HttpClient client, string email, string password)
    {
        var res = await client.PostAsJsonAsync("/auth/login", new { email, password });
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<LoginResponse>(JsonOptions);
        Assert.NotNull(body);
        Assert.NotNull(body!.User);
        return (body.Token, body.User.Role);
    }

    private static async Task<HttpResponseMessage> GetAsync(HttpClient client, string url, string token)
    {
        using var req = new HttpRequestMessage(HttpMethod.Get, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(req);
    }

    private static async Task<HttpResponseMessage> PostJsonAsync(HttpClient client, string url, string token, object body)
    {
        using var req = new HttpRequestMessage(HttpMethod.Post, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        req.Content = JsonContent.Create(body);
        return await client.SendAsync(req);
    }

    private static async Task<HttpResponseMessage> DeleteAsync(HttpClient client, string url, string token)
    {
        using var req = new HttpRequestMessage(HttpMethod.Delete, url);
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(req);
    }

    private static string ResolveConnectionString() =>
        Environment.GetEnvironmentVariable("HOLIDAYCALC_DB")
        ?? "Host=localhost;Port=5433;Database=boholidaycalc;Username=boholidaycalc;Password=boholidaycalc";

    public sealed class ApiFactory : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(Microsoft.AspNetCore.Hosting.IWebHostBuilder builder)
        {
            builder.UseEnvironment("Development");
            builder.ConfigureAppConfiguration((_, config) =>
            {
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:Default"] = ResolveConnectionString(),
                    ["Jwt:Key"] = "local-dev-key-only-boholidaycalc-please-change-1234567890",
                    ["Jwt:Issuer"] = "BoHolidayCalc",
                    ["Jwt:Audience"] = "BoHolidayCalcClient"
                });
            });
        }
    }

    private sealed record LoginResponse(string Token, UserDto User);
    private sealed record UserDto(Guid Id, string Email, string DisplayName, string Role, Guid? EmployeeId);
    private sealed record EmployeeDto(Guid Id, string OrgEmail);
}
