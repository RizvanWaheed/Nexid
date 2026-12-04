# syntax=docker/dockerfile:1.7
# One Dockerfile for every microservice:
#   docker build --build-arg PROJECT=src/Services/Session/Nexid.Session.Api/Nexid.Session.Api.csproj --build-arg APP_DLL=Nexid.Session.Api.dll --target service -t nexid/session .
#   (Kerberos: --target kerberos)
#   Authorization: --build-arg PROJECT=src/Services/Authz.Rbac/Nexid.Authz.Rbac.Api/Nexid.Authz.Rbac.Api.csproj --build-arg APP_DLL=Nexid.Authz.Rbac.Api.dll --target service -t nexid/authz-rbac
#   docker build --build-arg PROJECT=src/Gateway/Nexid.Gateway/Nexid.Gateway.csproj --build-arg APP_DLL=Nexid.Gateway.dll --target gateway -t nexid/gateway .
ARG PROJECT=src/Gateway/Nexid.Gateway/Nexid.Gateway.csproj
ARG APP_DLL=Nexid.Gateway.dll
# Toolchain pins (keep in step with global.json and Directory.Packages.props $(NexidRuntimePackageVersion)).
ARG DOTNET_SDK_VERSION=10.0.404
ARG DOTNET_RUNTIME_VERSION=10.0.15
ARG NODE_VERSION=26

# ── Angular 22 front end (served by the gateway) ───────────────────────────────
FROM node:${NODE_VERSION}-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json* ./
RUN npm install --no-audit --no-fund
COPY web/ ./
RUN npm run build

# ── .NET 10 build (SDK 10.0.4xx) ───────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/sdk:${DOTNET_SDK_VERSION} AS build
ARG PROJECT
WORKDIR /src
COPY global.json Directory.Build.props Directory.Packages.props ./
COPY src/ src/
RUN dotnet restore "$PROJECT"
RUN dotnet publish "$PROJECT" -c Release -o /app --no-restore

# ── Runtime base ────────────────────────────────────────────────────────────────
FROM mcr.microsoft.com/dotnet/aspnet:${DOTNET_RUNTIME_VERSION} AS runtime
ARG APP_DLL
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080 \
    DOTNET_gcServer=1 \
    APP_DLL=${APP_DLL}
EXPOSE 8080
# Swarm: loads Docker secrets (internal signing key, DB password) before start; harmless elsewhere.
COPY --chmod=0755 scripts/swarm-entrypoint.sh /app/swarm-entrypoint.sh
USER $APP_UID
ENTRYPOINT ["sh", "-c", "exec dotnet \"$APP_DLL\""]

# ── Microservice image ─────────────────────────────────────────────────────────
FROM runtime AS service
COPY --from=build /app .

# ── Kerberos (SPNEGO) image: GSSAPI from MIT krb5; keytab and krb5.conf are mounted at run time ──
FROM runtime AS kerberos
USER root
RUN apt-get update \
 && apt-get install -y --no-install-recommends libgssapi-krb5-2 libkrb5-3 \
 && rm -rf /var/lib/apt/lists/*
USER $APP_UID
COPY --from=build /app .

# ── Gateway image (YARP + Angular SPA) ─────────────────────────────────────────
FROM runtime AS gateway
COPY --from=build /app .
COPY --from=web /web/dist/nexid-web/ /app/wwwroot/
