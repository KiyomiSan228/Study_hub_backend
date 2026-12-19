# Сборка приложения
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY StudyHub_Project.Server.csproj ./
RUN dotnet restore StudyHub_Project.Server.csproj
COPY . .
RUN dotnet publish StudyHub_Project.Server.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    -p:UseAppHost=false
# Запуск приложения
FROM mcr.microsoft.com/dotnet/aspnet:8.0-bookworm-slim
WORKDIR /app
# Docker использует curl для проверки готовности API
RUN apt-get update && \
    apt-get install -y --no-install-recommends curl && \
    rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
USER app
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=5s --start-period=15s --retries=5 \
    CMD curl -fsS --max-time 4 http://localhost:8080/health || exit 1
ENTRYPOINT ["dotnet", "StudyHub_Project.Server.dll"]
