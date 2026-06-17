# syntax=docker/dockerfile:1
#
# Multi-stage build for the Fundo Loan Management API (.NET 6 ASP.NET Core).
#
# IMPORTANT: this Dockerfile is built with the build context set to `backend/src`
# (see docker-compose.yml -> services.api.build). All COPY paths below are
# therefore relative to `backend/src`, which is the folder that contains
# `src.sln` and the project folders.
#
# Build manually from the repo root with:
#   docker build -f backend/Dockerfile -t fundo-api backend/src

# ---------- Build stage ----------
FROM mcr.microsoft.com/dotnet/sdk:6.0 AS build
WORKDIR /src

# Copy the whole solution source. (We keep this simple and robust rather than
# copying csproj files one-by-one, so the build does not break if a project is
# added to or removed from src.sln.)
COPY . .

# Restore + publish the Web API. Restoring the solution pulls every referenced
# project (Web API, Abstractions, Tests, and the analyzer when present).
RUN dotnet restore src.sln
RUN dotnet publish Fundo.Applications.WebApi/Fundo.Applications.WebApi.csproj \
    -c Release \
    -o /app/publish

# ---------- Runtime stage ----------
FROM mcr.microsoft.com/dotnet/aspnet:6.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

# The container listens on 8080 (mapped to host 5080 by docker-compose).
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

ENTRYPOINT ["dotnet", "Fundo.Applications.WebApi.dll"]
