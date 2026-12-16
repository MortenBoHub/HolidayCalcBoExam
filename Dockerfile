FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY BoHolidayCalc.sln ./
COPY BoHolidayCalcAPI/BoHolidayCalcAPI.API/BoHolidayCalcAPI.API.csproj BoHolidayCalcAPI/BoHolidayCalcAPI.API/
COPY BoHolidayCalcService/BoHolidayCalcService.service/BoHolidayCalcService.service.csproj BoHolidayCalcService/BoHolidayCalcService.service/
COPY BoHolidayCalcRepo/BoHolidayCalcRepo.repo/BoHolidayCalcRepo.repo.csproj BoHolidayCalcRepo/BoHolidayCalcRepo.repo/
COPY BoHolidayCalcTests/BoHolidayCalcTests.csproj BoHolidayCalcTests/

RUN dotnet restore BoHolidayCalc.sln

COPY . .
RUN dotnet publish BoHolidayCalcAPI/BoHolidayCalcAPI.API/BoHolidayCalcAPI.API.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://0.0.0.0:8080
COPY --from=build /app/publish .
EXPOSE 8080
ENTRYPOINT ["dotnet", "BoHolidayCalcAPI.API.dll"]
