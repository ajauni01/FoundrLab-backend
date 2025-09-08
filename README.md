
# FoundrLab Backend (ASP.NET Core)

Production-ready Web API with cookie authentication, EF Core (PostgreSQL), and endpoints for problems, validations,
concepts, market analysis, evangelists, user management, and more.

## Quick start

1) Install .NET 8 SDK and Docker (or a local PostgreSQL).
2) Start Postgres:
   ```bash
   docker run --name foundrlab-pg -e POSTGRES_PASSWORD=secret -e POSTGRES_USER=foundrlab -e POSTGRES_DB=foundrlab -p 5432:5432 -d postgres:16
   ```
3) Trust dev HTTPS certs:
   ```bash
   dotnet dev-certs https --trust
   ```
4) Set environment variables (Development):
   - `DATABASE_URL=postgresql://foundrlab:secret@localhost:5432/foundrlab`
   - (Optional) `OPENAI_API_KEY=...`
5) Run the API:
   ```bash
   dotnet run --project StartupBuilder.API/StartupBuilder.API.csproj
   ```
   Swagger: https://localhost:7xxx/swagger

## Docker compose

```bash
docker compose up --build
```

## Notes
- Cookies are configured with `SameSite=None` and `Secure=Always` for cross-site usage with a Next.js frontend on https://localhost:3000
- CORS allows origin `http://localhost:3000` with credentials.
# FoundrLab-backend
