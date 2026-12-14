namespace BoHolidayCalcService.service.Common;

public sealed class AppErrorException : Exception
{
    public AppErrorException(int statusCode, string message) : base(message)
    {
        StatusCode = statusCode;
    }

    public int StatusCode { get; }
}
