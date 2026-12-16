# Imagen de la API. Contexto de build: raiz del repositorio.
#   docker build -f src/TransparenciaPuertoAdela.Api/Dockerfile -t portal-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props ./
COPY src/TransparenciaPuertoAdela.Contracts/TransparenciaPuertoAdela.Contracts.csproj src/TransparenciaPuertoAdela.Contracts/
COPY src/TransparenciaPuertoAdela.Domain/TransparenciaPuertoAdela.Domain.csproj src/TransparenciaPuertoAdela.Domain/
COPY src/TransparenciaPuertoAdela.Persistence/TransparenciaPuertoAdela.Persistence.csproj src/TransparenciaPuertoAdela.Persistence/
COPY src/TransparenciaPuertoAdela.Security/TransparenciaPuertoAdela.Security.csproj src/TransparenciaPuertoAdela.Security/
COPY src/TransparenciaPuertoAdela.Api/TransparenciaPuertoAdela.Api.csproj src/TransparenciaPuertoAdela.Api/
RUN dotnet restore src/TransparenciaPuertoAdela.Api/TransparenciaPuertoAdela.Api.csproj

COPY src/ src/
RUN dotnet publish src/TransparenciaPuertoAdela.Api/TransparenciaPuertoAdela.Api.csproj \
    -c Release --no-restore -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_EnableDiagnostics=0 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true
COPY --from=build /app/publish .
# Almacen privado de archivos (fuera del webroot): el volumen nombrado hereda este dueno no root.
RUN mkdir -p /var/lib/portal/archivos && chown -R $APP_UID:$APP_UID /var/lib/portal && chmod 700 /var/lib/portal/archivos
ENV Almacenamiento__RutaRaiz=/var/lib/portal/archivos
USER $APP_UID
EXPOSE 8080
HEALTHCHECK --interval=10s --timeout=5s --start-period=20s --retries=5 \
  CMD wget -q -O /dev/null http://127.0.0.1:8080/api/health || exit 1
ENTRYPOINT ["dotnet", "TransparenciaPuertoAdela.Api.dll"]
