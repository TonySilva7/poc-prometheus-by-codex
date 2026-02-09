# Etapa de build: usa SDK para restaurar, compilar e publicar.
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY ["ObservabilityDemo.Api.csproj", "./"]
RUN dotnet restore "ObservabilityDemo.Api.csproj"

COPY . .
RUN dotnet publish "ObservabilityDemo.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Etapa final: imagem menor apenas com runtime ASP.NET.
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Porta HTTP interna do container.
EXPOSE 8080

# Define binding da aplicação para facilitar execução em container.
ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "ObservabilityDemo.Api.dll"]
