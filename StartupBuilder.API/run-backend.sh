#!/bin/bash
echo "Starting ASP.NET Core backend on port 8080..."
export ASPNETCORE_URLS="http://0.0.0.0:8080"
dotnet run