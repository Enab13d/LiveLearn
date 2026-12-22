FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /
COPY ["Directory.Build.props", "Directory.Packages.props", "./"]
COPY ["src/services/Certificate/LiveLearn.Certificate.API/LiveLearn.Certificate.API.csproj", "src/services/Certificate/LiveLearn.Certificate.API/"]
COPY ["src/services/Certificate/LiveLearn.Certificate.Application/LiveLearn.Certificate.Application.csproj", "src/services/Certificate/LiveLearn.Certificate.Application/"]
COPY ["src/services/Certificate/LiveLearn.Certificate.Domain/LiveLearn.Certificate.Domain.csproj", "src/services/Certificate/LiveLearn.Certificate.Domain/"]
COPY ["src/services/Certificate/LiveLearn.Certificate.Infrastructure/LiveLearn.Certificate.Infrastructure.csproj", "src/services/Certificate/LiveLearn.Certificate.Infrastructure/"]
COPY ["src/Shared/LiveLearn.BuildingBlocks/LiveLearn.BuildingBlocks.csproj", "src/Shared/LiveLearn.BuildingBlocks/"]
COPY ["src/Shared/LiveLearn.Contracts/LiveLearn.Contracts.csproj", "src/Shared/LiveLearn.Contracts/"]
RUN dotnet restore "src/services/Certificate/LiveLearn.Certificate.API/LiveLearn.Certificate.API.csproj"
COPY . .
WORKDIR "/src/services/Certificate/LiveLearn.Certificate.API"
RUN dotnet build "LiveLearn.Certificate.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "LiveLearn.Certificate.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT [ "dotnet", "LiveLearn.Certificate.API.dll" ]