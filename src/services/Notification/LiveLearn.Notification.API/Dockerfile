FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER $APP_UID
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /
COPY ["Directory.Build.props", "Directory.Packages.props", "./"]
COPY ["src/services/Notification/LiveLearn.Notification.API/LiveLearn.Notification.API.csproj", "src/services/Notification/LiveLearn.Notification.API/"]
COPY ["src/services/Notification/LiveLearn.Notification.Application/LiveLearn.Notification.Application.csproj", "src/services/Notification/LiveLearn.Notification.Application/"]
COPY ["src/services/Notification/LiveLearn.Notification.Domain/LiveLearn.Notification.Domain.csproj", "src/services/Notification/LiveLearn.Notification.Domain/"]
COPY ["src/services/Notification/LiveLearn.Notification.Infrastructure/LiveLearn.Notification.Infrastructure.csproj", "src/services/Notification/LiveLearn.Notification.Infrastructure/"]
COPY ["src/Shared/LiveLearn.BuildingBlocks/LiveLearn.BuildingBlocks.csproj", "src/Shared/LiveLearn.BuildingBlocks/"]
COPY ["src/Shared/LiveLearn.Contracts/LiveLearn.Contracts.csproj", "src/Shared/LiveLearn.Contracts/"]
RUN dotnet restore "src/services/Notification/LiveLearn.Notification.API/LiveLearn.Notification.API.csproj"
COPY . .
WORKDIR "/src/services/Notification/LiveLearn.Notification.API"
RUN dotnet build "LiveLearn.Notification.API.csproj" -c $BUILD_CONFIGURATION -o /app/build

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "LiveLearn.Notification.API.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT [ "dotnet", "LiveLearn.Notification.API.dll" ]
