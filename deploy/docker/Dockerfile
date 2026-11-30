# Stage 1: Build & Publish con SDK de .NET 11
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /app

# Copiar archivos de solución y proyectos para restaurar dependencias (caché de Docker)
COPY RouteMind.slnx ./
COPY src/RouteMind.Domain/*.csproj ./src/RouteMind.Domain/
COPY src/RouteMind.Application/*.csproj ./src/RouteMind.Application/
COPY src/RouteMind.Infrastructure/*.csproj ./src/RouteMind.Infrastructure/
COPY src/RouteMind.Api/*.csproj ./src/RouteMind.Api/
COPY tests/RouteMind.Domain.UnitTests/*.csproj ./tests/RouteMind.Domain.UnitTests/
COPY tests/RouteMind.Application.UnitTests/*.csproj ./tests/RouteMind.Application.UnitTests/
COPY tests/RouteMind.IntegrationTests/*.csproj ./tests/RouteMind.IntegrationTests/

RUN dotnet restore RouteMind.slnx

# Copiar el código fuente completo y compilar la API
COPY . .
WORKDIR /app/src/RouteMind.Api
RUN dotnet publish -c Release -o /app/publish --no-restore

# Stage 2: Runtime ligero optimizado para producción (.NET 11 ASP.NET Core)
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

# Instalar dependencias para soporte de Proj/GEOS si se requieren a nivel nativo
RUN apt-get update && apt-get install -y --no-install-recommends \
    libgdiplus \
    && rm -rf /var/lib/apt/lists/*

COPY --from=build /app/publish .

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

ENTRYPOINT ["dotnet", "RouteMind.Api.dll"]
