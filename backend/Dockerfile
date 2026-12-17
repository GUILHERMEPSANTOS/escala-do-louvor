# Build da API (multi-stage): SDK para compilar, runtime enxuto para rodar.
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Restaura primeiro só os projetos, para aproveitar o cache de camadas.
COPY EscalaDoLouvor.sln ./
COPY src/EscalaDoLouvor.Domain/EscalaDoLouvor.Domain.csproj src/EscalaDoLouvor.Domain/
COPY src/EscalaDoLouvor.Application/EscalaDoLouvor.Application.csproj src/EscalaDoLouvor.Application/
COPY src/EscalaDoLouvor.Infrastructure/EscalaDoLouvor.Infrastructure.csproj src/EscalaDoLouvor.Infrastructure/
COPY src/EscalaDoLouvor.Api/EscalaDoLouvor.Api.csproj src/EscalaDoLouvor.Api/
RUN dotnet restore src/EscalaDoLouvor.Api/EscalaDoLouvor.Api.csproj

COPY src/ src/
RUN dotnet publish src/EscalaDoLouvor.Api/EscalaDoLouvor.Api.csproj \
    --configuration Release --no-restore --output /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
EXPOSE 5080
ENTRYPOINT ["dotnet", "EscalaDoLouvor.Api.dll"]
