FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["PersonIdentificationSystem.Domain/PersonIdentificationSystem.Domain.csproj", "PersonIdentificationSystem.Domain/"]
COPY ["PersonIdentificationSystem.Contracts/PersonIdentificationSystem.Contracts.csproj", "PersonIdentificationSystem.Contracts/"]
COPY ["PersonIdentificationSystem.Inference/PersonIdentificationSystem.Inference.csproj", "PersonIdentificationSystem.Inference/"]
COPY ["PersonIdentificationSystem.Recognition/PersonIdentificationSystem.Recognition.csproj", "PersonIdentificationSystem.Recognition/"]
RUN dotnet restore "PersonIdentificationSystem.Recognition/PersonIdentificationSystem.Recognition.csproj" -r linux-x64
COPY . .
RUN dotnet publish "PersonIdentificationSystem.Recognition/PersonIdentificationSystem.Recognition.csproj" -c Release -r linux-x64 --self-contained false -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0
WORKDIR /app
# SQLite database folder, writable by the non-root user also when a volume is mounted on it.
RUN mkdir -p /app/data && chown $APP_UID /app/data
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "PersonIdentificationSystem.Recognition.dll"]
