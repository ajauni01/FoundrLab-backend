
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080
EXPOSE 8443

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ./StartupBuilder.API/ StartupBuilder.API/
RUN dotnet restore StartupBuilder.API/StartupBuilder.API.csproj
RUN dotnet publish StartupBuilder.API/StartupBuilder.API.csproj -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "StartupBuilder.API.dll"]
