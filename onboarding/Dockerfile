# Contexto: raiz do repositório, porque o serviço referencia os building blocks.

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
# Só os .csproj antes do restore: a camada de pacotes é reaproveitada enquanto eles não mudarem.
COPY building-blocks/src/LivreWatt.BuildingBlocks.Messaging/*.csproj building-blocks/src/LivreWatt.BuildingBlocks.Messaging/
COPY building-blocks/src/LivreWatt.BuildingBlocks.Security/*.csproj building-blocks/src/LivreWatt.BuildingBlocks.Security/
COPY onboarding/src/LivreWatt.Onboarding.Api/*.csproj onboarding/src/LivreWatt.Onboarding.Api/
COPY onboarding/src/LivreWatt.Onboarding.Application/*.csproj onboarding/src/LivreWatt.Onboarding.Application/
COPY onboarding/src/LivreWatt.Onboarding.Domain/*.csproj onboarding/src/LivreWatt.Onboarding.Domain/
COPY onboarding/src/LivreWatt.Onboarding.Infra.Data/*.csproj onboarding/src/LivreWatt.Onboarding.Infra.Data/
COPY onboarding/src/LivreWatt.Onboarding.IntegrationEvents/*.csproj onboarding/src/LivreWatt.Onboarding.IntegrationEvents/
RUN dotnet restore onboarding/src/LivreWatt.Onboarding.Api/LivreWatt.Onboarding.Api.csproj
COPY building-blocks/src/ building-blocks/src/
COPY onboarding/src/ onboarding/src/
RUN dotnet publish onboarding/src/LivreWatt.Onboarding.Api/LivreWatt.Onboarding.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0
WORKDIR /app
COPY --from=build /app ./
USER $APP_UID
ENTRYPOINT ["dotnet", "LivreWatt.Onboarding.Api.dll"]
