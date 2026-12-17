FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
WORKDIR /app
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Restore from the project files alone, so a source-only change reuses the restore layer.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY Source/RankingUp.Background.Service/RankingUp.Background.Service.csproj Source/RankingUp.Background.Service/
COPY Source/RankingUp.Club.Application/RankingUp.Club.Application.csproj Source/RankingUp.Club.Application/
COPY Source/RankingUp.Club.Data/RankingUp.Club.Data.csproj Source/RankingUp.Club.Data/
COPY Source/RankingUp.Club.Domain/RankingUp.Club.Domain.csproj Source/RankingUp.Club.Domain/
COPY Source/RankingUp.Core/RankingUp.Core.csproj Source/RankingUp.Core/
COPY Source/RankingUp.Player.Application/RankingUp.Player.Application.csproj Source/RankingUp.Player.Application/
COPY Source/RankingUp.Player.Data/RankingUp.Player.Data.csproj Source/RankingUp.Player.Data/
COPY Source/RankingUp.Player.Domain/RankingUp.Player.Domain.csproj Source/RankingUp.Player.Domain/
COPY Source/RankingUp.Sport.Application/RankingUp.Sport.Application.csproj Source/RankingUp.Sport.Application/
COPY Source/RankingUp.Sport.Data/RankingUp.Sport.Data.csproj Source/RankingUp.Sport.Data/
COPY Source/RankingUp.Sport.Domain/RankingUp.Sport.Domain.csproj Source/RankingUp.Sport.Domain/
COPY Source/RankingUp.Tournament.Application/RankingUp.Tournament.Application.csproj Source/RankingUp.Tournament.Application/
COPY Source/RankingUp.Tournament.Data/RankingUp.Tournament.Data.csproj Source/RankingUp.Tournament.Data/
COPY Source/RankingUp.Tournament.Domain/RankingUp.Tournament.Domain.csproj Source/RankingUp.Tournament.Domain/
COPY Source/RankingUp.WebApp.API/RankingUp.WebApp.API.csproj Source/RankingUp.WebApp.API/
RUN dotnet restore "Source/RankingUp.WebApp.API/RankingUp.WebApp.API.csproj"
COPY Source/ Source/

FROM build AS publish
RUN dotnet publish "Source/RankingUp.WebApp.API/RankingUp.WebApp.API.csproj" -c Release -o /app/publish --no-restore /p:UseAppHost=false

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
# Non-root user shipped with the .NET images (APP_UID=1654).
USER $APP_UID
ENTRYPOINT ["dotnet", "RankingUp.WebApp.API.dll"]
