FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["src/HNCApp.Web/HNCApp.Web.csproj", "src/HNCApp.Web/"]
COPY ["src/HNCApp.Infrastructure/HNCApp.Infrastructure.csproj", "src/HNCApp.Infrastructure/"]
COPY ["src/HNCApp.Application/HNCApp.Application.csproj", "src/HNCApp.Application/"]
COPY ["src/HNCApp.Domain/HNCApp.Domain.csproj", "src/HNCApp.Domain/"]

RUN dotnet restore "src/HNCApp.Web/HNCApp.Web.csproj"

COPY . .

WORKDIR "/src/src/HNCApp.Web"
RUN dotnet publish "HNCApp.Web.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

# Render inyecta PORT; Docker Compose usa 8080 por defecto.
ENTRYPOINT ["/bin/sh", "-c", "exec dotnet HNCApp.Web.dll --urls http://0.0.0.0:${PORT:-8080}"]
