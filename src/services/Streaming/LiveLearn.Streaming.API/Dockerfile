FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
# The transcoding worker runs ffmpeg/ffprobe from PATH.
RUN apt-get update \
    && apt-get install -y --no-install-recommends ffmpeg \
    && rm -rf /var/lib/apt/lists/*
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /
COPY ["Directory.Build.props", "Directory.Packages.props", "./"]
COPY ["src/services/Streaming/LiveLearn.Streaming.API/LiveLearn.Streaming.API.csproj", "src/services/Streaming/LiveLearn.Streaming.API/"]
COPY ["src/services/Streaming/LiveLearn.Streaming.Application/LiveLearn.Streaming.Application.csproj", "src/services/Streaming/LiveLearn.Streaming.Application/"]
COPY ["src/services/Streaming/LiveLearn.Streaming.Domain/LiveLearn.Streaming.Domain.csproj", "src/services/Streaming/LiveLearn.Streaming.Domain/"]
COPY ["src/services/Streaming/LiveLearn.Streaming.Infrastructure/LiveLearn.Streaming.Infrastructure.csproj", "src/services/Streaming/LiveLearn.Streaming.Infrastructure/"]
COPY ["src/Shared/LiveLearn.BuildingBlocks/LiveLearn.BuildingBlocks.csproj", "src/Shared/LiveLearn.BuildingBlocks/"]
COPY ["src/Shared/LiveLearn.Contracts/LiveLearn.Contracts.csproj", "src/Shared/LiveLearn.Contracts/"]
RUN dotnet restore "src/services/Streaming/LiveLearn.Streaming.API/LiveLearn.Streaming.API.csproj"
COPY . .
WORKDIR "/src/services/Streaming/LiveLearn.Streaming.API"
RUN dotnet build "LiveLearn.Streaming.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "LiveLearn.Streaming.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT [ "dotnet", "LiveLearn.Streaming.API.dll" ]
