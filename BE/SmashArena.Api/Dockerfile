FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS base
USER app
WORKDIR /app
EXPOSE 8080
EXPOSE 8081

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG BUILD_CONFIGURATION=Release
WORKDIR /src
COPY ["SmashArena.Api/SmashArena.Api.csproj", "SmashArena.Api/"]
COPY ["SmashArena.BusinessLogic/SmashArena.BusinessLogic.csproj", "SmashArena.BusinessLogic/"]
COPY ["SmashArena.Common/SmashArena.Common.csproj", "SmashArena.Common/"]
COPY ["SmashArena.Repositories/SmashArena.Repositories.csproj", "SmashArena.Repositories/"]
COPY ["SmashArena.DataAccess/SmashArena.DataAccess.csproj", "SmashArena.DataAccess/"]
RUN dotnet restore "./SmashArena.Api/./SmashArena.Api.csproj"
COPY . .
WORKDIR "/src/SmashArena.Api"
RUN dotnet build "./SmashArena.Api.csproj" -c $BUILD_CONFIGURATION -o /app/build --no-restore

FROM build AS publish
ARG BUILD_CONFIGURATION=Release
RUN dotnet publish "./SmashArena.Api.csproj" -c $BUILD_CONFIGURATION -o /app/publish /p:UseAppHost=false --no-restore

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "SmashArena.Api.dll"]