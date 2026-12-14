namespace BoHolidayCalcService.service.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Key { get; set; } = string.Empty;
    public string Issuer { get; set; } = "BoHolidayCalc";
    public string Audience { get; set; } = "BoHolidayCalcClient";
    public int ExpiresInMinutes { get; set; } = 60;
}
