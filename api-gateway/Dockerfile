# Contexto: raiz do repositório. O front é compilado aqui e vai para o wwwroot do gateway,
# que o serve na mesma origem da API (ADR 0002).

FROM node:24-slim AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci --ignore-scripts
COPY web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src
# Só os .csproj antes do restore: a camada de pacotes é reaproveitada enquanto eles não mudarem.
COPY building-blocks/src/LivreWatt.BuildingBlocks.Security/*.csproj building-blocks/src/LivreWatt.BuildingBlocks.Security/
COPY api-gateway/src/LivreWatt.ApiGateway/*.csproj api-gateway/src/LivreWatt.ApiGateway/
RUN dotnet restore api-gateway/src/LivreWatt.ApiGateway/LivreWatt.ApiGateway.csproj
COPY building-blocks/src/LivreWatt.BuildingBlocks.Security/ building-blocks/src/LivreWatt.BuildingBlocks.Security/
COPY api-gateway/src/LivreWatt.ApiGateway/ api-gateway/src/LivreWatt.ApiGateway/
RUN dotnet publish api-gateway/src/LivreWatt.ApiGateway/LivreWatt.ApiGateway.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
COPY --from=web /web/dist/web/browser ./wwwroot
# Diretório das chaves do Data Protection, montado como volume no compose. Criado aqui com o
# dono certo porque o processo roda sem root e não conseguiria criá-lo.
RUN mkdir -p /keys && chown $APP_UID /keys
USER $APP_UID
ENTRYPOINT ["dotnet", "LivreWatt.ApiGateway.dll"]
