#!/bin/bash
export ASPNETCORE_ENVIRONMENT=Development
export ASPNETCORE_URLS=http://0.0.0.0:8080
export DATABASE_URL="${DATABASE_URL}"
export OPENAI_API_KEY="${OPENAI_API_KEY}"

echo "Starting ASP.NET Core on port 8080..."
dotnet run --project StartupBuilder.API.csproj