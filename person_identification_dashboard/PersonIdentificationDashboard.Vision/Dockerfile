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


FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
COPY ["PersonIdentificationDashboard.Domain/PersonIdentificationDashboard.Domain.csproj", "PersonIdentificationDashboard.Domain/"]
COPY ["PersonIdentificationDashboard.Contracts/PersonIdentificationDashboard.Contracts.csproj", "PersonIdentificationDashboard.Contracts/"]
COPY ["PersonIdentificationDashboard.Inference/PersonIdentificationDashboard.Inference.csproj", "PersonIdentificationDashboard.Inference/"]
COPY ["PersonIdentificationDashboard.Vision/PersonIdentificationDashboard.Vision.csproj", "PersonIdentificationDashboard.Vision/"]
RUN dotnet restore "PersonIdentificationDashboard.Vision/PersonIdentificationDashboard.Vision.csproj" -r linux-x64
COPY . .
RUN dotnet publish "PersonIdentificationDashboard.Vision/PersonIdentificationDashboard.Vision.csproj" -c Release -r linux-x64 --self-contained false -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "PersonIdentificationDashboard.Vision.dll"]
