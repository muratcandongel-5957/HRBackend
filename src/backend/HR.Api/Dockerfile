FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY global.json Directory.Build.props ./
COPY src/backend/HR.Api/HR.Api.csproj src/backend/HR.Api/
COPY src/backend/HR.Infrastructure/HR.Infrastructure.csproj src/backend/HR.Infrastructure/
RUN dotnet restore src/backend/HR.Api/HR.Api.csproj
COPY src/backend/ src/backend/
RUN dotnet publish src/backend/HR.Api/HR.Api.csproj -c Release --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
USER root
RUN apt-get update && apt-get install -y --no-install-recommends curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "HR.Api.dll"]
