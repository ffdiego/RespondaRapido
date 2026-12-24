# Telas
FROM node:24-slim AS client
WORKDIR /src/client
COPY RespondaRapido/client/package.json RespondaRapido/client/package-lock.json ./
RUN npm ci --no-audit --no-fund
COPY RespondaRapido/client/ ./
RUN npm run build

# Servidor
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS server
WORKDIR /src
COPY RespondaRapido/RespondaRapido.csproj ./
RUN dotnet restore
COPY RespondaRapido/ ./
COPY --from=client /src/wwwroot ./wwwroot
RUN dotnet publish --no-restore -c Release -o /app -p:SkipClient=true

# Só o necessário para rodar
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=server /app ./
ENV ASPNETCORE_HTTP_PORTS="" Quiz__OpenBrowserOnStart=false
USER $APP_UID
EXPOSE 5078
ENTRYPOINT ["dotnet", "RespondaRapido.dll", "--urls", "http://0.0.0.0:5078"]
