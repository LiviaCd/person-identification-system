FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["PersonIdentificationSystem.Domain/PersonIdentificationSystem.Domain.csproj", "PersonIdentificationSystem.Domain/"]
COPY ["PersonIdentificationSystem.Contracts/PersonIdentificationSystem.Contracts.csproj", "PersonIdentificationSystem.Contracts/"]
COPY ["PersonIdentificationSystem.Alerts/PersonIdentificationSystem.Alerts.csproj", "PersonIdentificationSystem.Alerts/"]
RUN dotnet restore "PersonIdentificationSystem.Alerts/PersonIdentificationSystem.Alerts.csproj"
COPY . .
RUN dotnet publish "PersonIdentificationSystem.Alerts/PersonIdentificationSystem.Alerts.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
# SQLite database folder, writable by the non-root user also when a volume is mounted on it.
RUN mkdir -p /app/data && chown $APP_UID /app/data
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PersonIdentificationSystem.Alerts.dll"]
