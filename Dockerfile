# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Project files first, so restored packages are cached until a dependency changes.
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/ShipManagement.Api/*.csproj src/ShipManagement.Api/
COPY src/ShipManagement.Core/*.csproj src/ShipManagement.Core/
COPY src/ShipManagement.DbMigrator/*.csproj src/ShipManagement.DbMigrator/
COPY src/ShipManagement.Infrastructure/*.csproj src/ShipManagement.Infrastructure/
RUN dotnet restore src/ShipManagement.Api/ShipManagement.Api.csproj \
 && dotnet restore src/ShipManagement.DbMigrator/ShipManagement.DbMigrator.csproj

COPY src/ src/
COPY database/ database/
RUN dotnet publish src/ShipManagement.Api/ShipManagement.Api.csproj -c Release --no-restore -o /out/api \
 && dotnet publish src/ShipManagement.DbMigrator/ShipManagement.DbMigrator.csproj -c Release --no-restore -o /out/migrator

FROM mcr.microsoft.com/dotnet/runtime:10.0 AS migrator
WORKDIR /app
COPY --from=build /out/migrator .
USER $APP_UID
ENTRYPOINT ["dotnet", "ShipManagement.DbMigrator.dll"]

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS api
WORKDIR /app
COPY --from=build /out/api .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "ShipManagement.Api.dll"]
