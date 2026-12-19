# See https://aka.ms/customizecontainer to learn how to customize your debug container and how Visual Studio uses this Dockerfile to build your images for faster debugging.

# This stage is used when running from VS in fast mode (Default for Debug configuration)
#
# Ubuntu 22.04, not Microsoft's usual Debian 12 aspnet image: OpenCvSharp4.runtime.linux-x64's
# native OpenCvSharpExtern.so (video capture backend) is built against Ubuntu 20.04/22.04-era
# shared library ABIs (libavcodec.so.58, libtesseract.so.4, ...) that Debian 12 no longer ships
# (it has the newer .so.59 etc.). Ubuntu 22.04 still carries the old sonames these need.
FROM ubuntu:22.04 AS base
RUN apt-get update \
    && apt-get install -y --no-install-recommends wget ca-certificates \
    && wget -q https://packages.microsoft.com/config/ubuntu/22.04/packages-microsoft-prod.deb -O /tmp/packages-microsoft-prod.deb \
    && dpkg -i /tmp/packages-microsoft-prod.deb \
    && rm /tmp/packages-microsoft-prod.deb \
    && apt-get update \
    && apt-get install -y --no-install-recommends \
        aspnetcore-runtime-9.0 \
        libgtk2.0-0 libgomp1 ffmpeg libtesseract4 libtiff5 libopenexr25 \
    && rm -rf /var/lib/apt/lists/*
RUN groupadd -r app && useradd -r -g app -m app
USER app
WORKDIR /app
EXPOSE 8080
EXPOSE 8081


# This stage is used to build the service project
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["PersonIdentificationDashboard.Contracts/PersonIdentificationDashboard.Contracts.csproj", "PersonIdentificationDashboard.Contracts/"]
COPY ["PersonIdentificationDashboard.Inference/PersonIdentificationDashboard.Inference.csproj", "PersonIdentificationDashboard.Inference/"]
COPY ["PersonIdentificationDashboard.Domain/PersonIdentificationDashboard.Domain.csproj", "PersonIdentificationDashboard.Domain/"]
COPY ["PersonIdentificationDashboard.Application/PersonIdentificationDashboard.Application.csproj", "PersonIdentificationDashboard.Application/"]
COPY ["PersonIdentificationDashboard.Infrastructure/PersonIdentificationDashboard.Infrastructure.csproj", "PersonIdentificationDashboard.Infrastructure/"]
COPY ["PersonIdentificationDashboard.Persistence/PersonIdentificationDashboard.Persistence.csproj", "PersonIdentificationDashboard.Persistence/"]
COPY ["PersonIdentificationDashboard.Presentation/PersonIdentificationDashboard.Presentation.csproj", "PersonIdentificationDashboard.Presentation/"]
RUN dotnet restore "./PersonIdentificationDashboard.Presentation/PersonIdentificationDashboard.Presentation.csproj" -r linux-x64
COPY . .
WORKDIR "/src/PersonIdentificationDashboard.Presentation"
RUN dotnet build "./PersonIdentificationDashboard.Presentation.csproj" -c $BUILD_CONFIGURATION -r linux-x64 --self-contained false -o /app/build

# This stage is used to publish the service project to be copied to the final stage
FROM build AS publish
ARG BUILD_CONFIGURATION=Release
# -r linux-x64 is required so RID-specific native libraries (OpenCvSharp's video capture
# backend) are actually copied into the publish output; a portable publish omits them.
RUN dotnet publish "./PersonIdentificationDashboard.Presentation.csproj" -c $BUILD_CONFIGURATION -r linux-x64 --self-contained false -o /app/publish /p:UseAppHost=false

# This stage is used in production or when running from VS in regular mode (Default when not using the Debug configuration)
FROM base AS final
WORKDIR /app
# SQLite database folder. Created as the "app" user so a volume mounted here stays writable.
RUN mkdir -p /app/data
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "PersonIdentificationDashboard.Presentation.dll"]