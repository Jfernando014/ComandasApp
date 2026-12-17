# Stage 1: Build & Publish (.NET 10 SDK + Blazor WebAssembly Host)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar archivos de solución y proyectos primero para aprovechar la caché de Docker
COPY ComandasApp.slnx ./
COPY ComandasApp/ComandasApp.csproj ComandasApp/
COPY ComandasApp.Application/ComandasApp.Application.csproj ComandasApp.Application/
COPY ComandasApp.Client/ComandasApp.Client.csproj ComandasApp.Client/
COPY ComandasApp.Contracts/ComandasApp.Contracts.csproj ComandasApp.Contracts/
COPY ComandasApp.Domain/ComandasApp.Domain.csproj ComandasApp.Domain/
COPY ComandasApp.Infrastructure/ComandasApp.Infrastructure.csproj ComandasApp.Infrastructure/

RUN dotnet restore ComandasApp/ComandasApp.csproj

# Copiar el código fuente y publicar
COPY . .
RUN dotnet publish ComandasApp/ComandasApp.csproj -c Release -o /app/publish --no-restore

# Stage 2: Runtime ligero ASP.NET Core 10
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_RUNNING_IN_CONTAINER=true \
    ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "ComandasApp.dll"]
