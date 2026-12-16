namespace BoHolidayCalcService.service.Auth;

public sealed record LoginRequest(string Email, string Password);
public sealed record LoginResponse(string Token, UserDto User);
public sealed record UserDto(Guid Id, string Email, string DisplayName, string Role, Guid? EmployeeId);
public sealed record CreateUserRequest(string Email, string DisplayName, string Password, string Role, Guid? EmployeeId);

public static class UserDtoMapper
{
    public static UserDto ToDto(BoHolidayCalcRepo.repo.Entities.UserEntity user) =>
        new(user.Id, user.Email, user.DisplayName, user.Role, user.EmployeeId);
}
