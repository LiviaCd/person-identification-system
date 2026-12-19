FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["PersonIdentificationDashboard.Domain/PersonIdentificationDashboard.Domain.csproj", "PersonIdentificationDashboard.Domain/"]
COPY ["PersonIdentificationDashboard.Contracts/PersonIdentificationDashboard.Contracts.csproj", "PersonIdentificationDashboard.Contracts/"]
COPY ["PersonIdentificationDashboard.Inference/PersonIdentificationDashboard.Inference.csproj", "PersonIdentificationDashboard.Inference/"]
COPY ["PersonIdentificationDashboard.Recognition/PersonIdentificationDashboard.Recognition.csproj", "PersonIdentificationDashboard.Recognition/"]
RUN dotnet restore "PersonIdentificationDashboard.Recognition/PersonIdentificationDashboard.Recognition.csproj" -r linux-x64
COPY . .
RUN dotnet publish "PersonIdentificationDashboard.Recognition/PersonIdentificationDashboard.Recognition.csproj" -c Release -r linux-x64 --self-contained false -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
# SQLite database folder, writable by the non-root user also when a volume is mounted on it.
RUN mkdir -p /app/data && chown $APP_UID /app/data
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PersonIdentificationDashboard.Recognition.dll"]
