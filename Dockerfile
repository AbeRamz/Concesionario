# Etapa 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /app

# Copiar archivos del proyecto
COPY Concesionario/*.csproj ./Concesionario/
RUN dotnet restore ./Concesionario/Concesionario.csproj

# Copiar todo el código
COPY Concesionario/. ./Concesionario/
RUN dotnet publish ./Concesionario/Concesionario.csproj -c Release -o /app/publish

# Etapa 2: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 80
EXPOSE 443

ENTRYPOINT ["dotnet", "Concesionario.dll"]