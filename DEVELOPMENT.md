# Developer Setup Guide

This guide covers local development setup, debugging, and API exploration for the Retail Media Availability Engine.

## Prerequisites

- **.NET 8.0 SDK** — [Download](https://dotnet.microsoft.com/download/dotnet/8.0)
- **VS Code** with [C# extension](https://marketplace.visualstudio.com/items?itemName=ms-dotnettools.csharp) (ms-dotnettools.csharp)
- **Docker** (optional, for containerized debugging)

## Quick Start

### 1. Clone and Restore

```bash
git clone https://github.com/mohantn/retail-media-inventory.git
cd retail-media-inventory
dotnet restore
```

### 2. VS Code Extensions (Recommended)

Open `.vscode/extensions.json` recommendations:
- `ms-dotnettools.csharp` — C# support and debugging
- `ms-dotnettools.vscode-dotnet-runtime` — .NET runtime support
- `ms-vscode-remote.remote-containers` — Docker debugging
- `ms-vscode.docker` — Docker management

Install via: `View → Extensions → Show Recommended` or manually install each.

---

## Local Debugging

### Start Debugging

**Press `F5`** or use `Run → Start Debugging` in VS Code.

The application will:
1. Build automatically (via `preLaunchTask`)
2. Start on **http://localhost:5222**
3. Open Swagger UI automatically

### Debug Tasks

| Shortcut | Action |
|----------|--------|
| **F5** | Start debugging with breakpoints |
| **F10** | Step over (next line) |
| **F11** | Step into function |
| **Shift+F11** | Step out of function |
| **Ctrl+Shift+B** | Build project |

### Set Breakpoints

- Click in the left margin next to line numbers
- Breakpoint appears as red dot
- Execution pauses when breakpoint is hit
- Inspect variables in the "Variables" panel

### Example: Debug an API Call

1. Set breakpoint in `src/RetailMedia.AvailabilityEngine.Api/Controllers/AvailabilityController.cs`
2. Press **F5** to start debugging
3. Open Swagger UI at http://localhost:5222/swagger
4. Execute an API endpoint (e.g., `GET /api/v1/availability`)
5. Execution pauses at breakpoint — inspect variables, call stack, etc.

---

## VS Code Build & Run Tasks

Accessible via `Ctrl+Shift+P → Tasks: Run Task`:

### Build Task (`Ctrl+Shift+B`)

```bash
Ctrl+Shift+B
```

Compiles the project. Output appears in terminal. Build must succeed before debugging.

### Run Task

```
Ctrl+Shift+P → Tasks: Run Task → run
```

Starts the application without debugging on **http://localhost:5222**.

### Watch Task (Fast Iteration)

```
Ctrl+Shift+P → Tasks: Run Task → watch
```

Monitors source files and restarts application automatically on changes. Ideal for TDD or rapid iteration.

---

## Swagger UI & API Documentation

### Access Swagger UI

Swagger is available at:
- **Local development:** http://localhost:5222/swagger
- **Docker:** http://localhost:5222/swagger
- **All environments** (dev, staging, prod)

### Features

- **Interactive API Explorer** — Try endpoints with real requests
- **Request/Response Examples** — See schemas and data types
- **Authentication** — X-Api-Key header configured for all endpoints
- **API Key Testing** — Paste your API key into "Authorize" button

### Example: Query Availability via Swagger

1. Open Swagger UI: http://localhost:5222/swagger
2. Click **Authorize** button
3. Enter your API key (format: `rmk_...`)
4. Click on `GET /api/v1/availability` endpoint
5. Fill in query parameters (placementId, startDate, endDate)
6. Click **Try it out**
7. View response

### XML Documentation

The API includes XML comments from C# code (see `GenerateDocumentationFile` in `.csproj`). Swagger automatically extracts these to populate descriptions.

---

## Docker Debugging

### Prerequisites

- Docker installed and running
- VS Code Remote - Containers extension

### Option 1: Debug Container via debugger attach

1. **Build and start container:**
   ```bash
   docker compose up --build api
   ```

2. **Attach debugger in VS Code:**
   - Press `F5` or select "Debug Docker Container" from launch config
   - VS Code attaches to running container
   - Set breakpoints normally
   - Execution pauses when breakpoints hit

### Option 2: Debug inside container

1. **Open in Container:**
   - `Ctrl+Shift+P → Dev Containers: Open Folder in Container`
   - VS Code rebuilds container with dev tools
   - Press `F5` to debug inside container

---

## Application Configuration

### Port Configuration

The application listens on **http://localhost:5222** (default).

**Configuration sources (in order):**
1. `Properties/launchSettings.json` — Local development
2. Environment variable `ASPNETCORE_URLS` — Override
3. `Program.cs` — Code defaults

### Environment Variables

Create `.env` file in project root (see `.env.example`):

```bash
cp .env.example .env
# Edit .env with your values
```

Key variables:
- `ASPNETCORE_ENVIRONMENT` — Development, Staging, Production
- `DB_PROVIDER` — sqlite, postgresql, sqlserver
- `CONNECTION_STRING` — Database connection
- `REDIS_CONNECTION_STRING` — Cache provider
- `CACHE_PROVIDER` — memory or redis

### Database

SQLite is default for development (no setup needed). For PostgreSQL:

```bash
# Use docker-compose
docker compose up postgres redis
```

---

## Troubleshooting

### Port 5222 Already in Use

```bash
# Find process using port 5222
lsof -i :5222

# Kill process (replace PID with result above)
kill -9 <PID>
```

### C# Extension Not Working

1. Check installed: `View → Extensions → C#` should show `ms-dotnettools.csharp` as "Enabled"
2. If grayed out, click "Enable" 
3. If not installed, search for "C#" and install `ms-dotnettools.csharp`
4. Reload VS Code (`Ctrl+Shift+P → Developer: Reload Window`)

### Debugger Won't Start

1. Verify build succeeds: `Ctrl+Shift+B` should complete with no errors
2. Check Program.cs is valid: `dotnet build`
3. Check `.vscode/launch.json` path is correct
4. Kill any lingering `dotnet run` processes: `pkill -f "dotnet run"`
5. Reload VS Code window

### Swagger UI Returns 404

1. Verify application is running on port 5222: `curl http://localhost:5222/health`
2. Check `Program.cs` contains `app.UseSwagger()` 
3. Verify `AddSwaggerGen()` is called in Program.cs

### Can't Attach to Docker Container

1. Verify container is running: `docker ps`
2. Check container logs: `docker logs <container_id>`
3. Install VS Code "Remote Containers" extension
4. Ensure Dockerfile includes debug tools (vsdbg)

---

## Security Notes ⚠️

**These tools are development-only. DO NOT expose to production:**

- ❌ **Swagger UI** — Exposes API surface and internal details; disable in production or protect with authentication
- ❌ **Debug ports** — Never expose debugger ports to public networks
- ❌ **Secrets in launch.json** — Never hardcode API keys or passwords; use `.env` file in `.gitignore`
- ❌ **Debug symbols** — Strip debug symbols from production builds

### Before Committing

- [ ] Remove debug symbols if modified build config
- [ ] Verify `.env` file is in `.gitignore` (never commit)
- [ ] Check Swagger is protected in production code
- [ ] Confirm no secrets in `launch.json` or `tasks.json`

---

## Advanced: Debugging with Multiple Processes

See `.vscode/launch.json` for compound configurations to debug multiple services simultaneously.

Example: Debug API + Background Service
```json
"compounds": [
  {
    "name": "Debug All",
    "configurations": ["Debug Local (.NET)", "Debug Background Service"]
  }
]
```

---

## Links & Resources

- [VS Code C# Debugging](https://code.visualstudio.com/docs/csharp/debugging)
- [Swagger/OpenAPI Docs](https://swagger.io/tools/swagger-ui/)
- [.NET 8.0 Docs](https://docs.microsoft.com/en-us/dotnet/)
- [Entity Framework Core](https://docs.microsoft.com/en-us/ef/core/)

---

**Questions?** Check logs in VS Code Debug Console or open an issue on GitHub.
