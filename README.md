# PC Price Intelligence

A web-based PC configuration and compatibility platform built with Blazor Server.

> University project for the module *Web Intelligence* (THWS, winter semester 2025/26). Built to
> practise Blazor Server, EF Core with PostgreSQL, and integrating a hosted LLM (Gemini) into a
> .NET web app. Unit tests cover spec extraction, compatibility rules and build ownership; the
> compatibility rules are heuristic rather than exhaustive.

## Prerequisites

- [.NET 9 SDK](https://dotnet.microsoft.com/download/dotnet/9.0)
- [PostgreSQL](https://www.postgresql.org/download/) (or use Docker)
- [Google Gemini API Key](https://makersuite.google.com/app/apikey)

## Quick Start

### Option 1: Local Development

1. **Clone the repository**
   ```bash
   git clone https://github.com/mo-ayoubi/PCPriceIntelligence.git
   cd PCPriceIntelligence
   ```

2. **Configure the application**

   Keep credentials out of `appsettings.json` and store them as user secrets
   (the project already has a `UserSecretsId`):
   ```bash
   cd web
   dotnet user-secrets set "ConnectionStrings:DefaultConnection" "Host=localhost;Database=pcpriceintelligence;Username=postgres;Password=<your-password>"
   dotnet user-secrets set "Gemini:ApiKey" "<your-key>"
   dotnet user-secrets set "ADMIN_PASSWORD" "<admin-password>"
   cd ..
   ```

3. **Run database migrations** (optional, the app also applies them on startup)
   ```bash
   dotnet ef database update --project web
   ```

4. **Run the application**
   ```bash
   dotnet run --project web
   ```

5. **Access the app**
   - URL: `http://localhost:5216` (or `https://localhost:7183` with `--launch-profile https`)
   - Admin credentials: `ADMIN_EMAIL` (default `admin@pcbuilder.com`) and `ADMIN_PASSWORD`; `ADMIN_PASSWORD` is required (startup fails if unset).

---

### Option 2: Docker (Recommended)

1. **Clone and navigate**
   ```bash
   git clone https://github.com/mo-ayoubi/PCPriceIntelligence.git
   cd PCPriceIntelligence
   ```

2. **Create your `.env`**
   ```bash
   cp .env.example .env
   # then edit .env: POSTGRES_PASSWORD, GEMINI_API_KEY, ADMIN_EMAIL, ADMIN_PASSWORD
   ```

3. **Run with Docker Compose**
   ```bash
   docker-compose up --build
   ```

4. **Access the app**
   - URL: `http://localhost:8080`
   - Log in with `ADMIN_EMAIL` / `ADMIN_PASSWORD` from your `.env`.

---

## Configuration

| Variable | Description | Default |
|----------|-------------|---------|
| `ConnectionStrings__DefaultConnection` | PostgreSQL connection string | - |
| `Gemini__ApiKey` | Google Gemini API key | - |
| `ADMIN_EMAIL` | Admin user email | `admin@pcbuilder.com` |
| `ADMIN_PASSWORD` | Admin user password | *required* — startup fails if unset |
| `POSTGRES_PASSWORD` | Database password (Docker Compose, `.env`) | *required* |
| `GEMINI_API_KEY` | Gemini API key (Docker Compose, `.env`) | - |

## Features

- **Component Browser**: Browse CPUs, GPUs, RAM, and other PC components
- **Build Configurator**: Create custom PC builds with real-time compatibility checking
- **AI Analysis**: Get AI-powered recommendations and bottleneck analysis
- **Admin Panel**: Manual scraping controls and data management
- **Automated data collection**: Playwright-based scraper reads listing and detail pages, extracts specifications with rule-based parsing and only stores components with complete specs. A daily background job keeps prices current.

## Project Structure

```
├── Domain/                    # Entities, Enums
├── web/                       # Blazor Server application
│   ├── Components/            # Razor components
│   ├── Services/              # Business logic, scrapers, Gemini client
│   ├── Data/                  # ApplicationDbContext, ApplicationUser, DbInitializer
│   └── Migrations/            # EF Core migrations
├── PCPriceIntelligence.Tests/ # xUnit tests
├── Dockerfile
└── docker-compose.yml
```

## Tests

```bash
dotnet test
```

## License

University project. All rights reserved.