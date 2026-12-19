FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["PersonIdentificationDashboard.Domain/PersonIdentificationDashboard.Domain.csproj", "PersonIdentificationDashboard.Domain/"]
COPY ["PersonIdentificationDashboard.Contracts/PersonIdentificationDashboard.Contracts.csproj", "PersonIdentificationDashboard.Contracts/"]
COPY ["PersonIdentificationDashboard.Alerts/PersonIdentificationDashboard.Alerts.csproj", "PersonIdentificationDashboard.Alerts/"]
RUN dotnet restore "PersonIdentificationDashboard.Alerts/PersonIdentificationDashboard.Alerts.csproj"
COPY . .
RUN dotnet publish "PersonIdentificationDashboard.Alerts/PersonIdentificationDashboard.Alerts.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
# SQLite database folder, writable by the non-root user also when a volume is mounted on it.
RUN mkdir -p /app/data && chown $APP_UID /app/data
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PersonIdentificationDashboard.Alerts.dll"]
