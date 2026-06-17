# Loan Management System

A full-stack **Loan Management System**: a .NET 6 ASP.NET Core API exposing RESTful
loan endpoints, backed by SQL Server, secured with Keycloak (Google federation),
and consumed by an Angular 19 single-page app.

For the design rationale — Vertical Slice Architecture, DDD, the CQRS read/write
split and the FUNDO001 analyzer that enforces it — see **[ARCHITECTURE.md](./ARCHITECTURE.md)**.

---

## Tech stack

| Layer        | Technology                                                        |
| ------------ | ----------------------------------------------------------------- |
| Backend      | .NET 6 / ASP.NET Core — Vertical Slice Architecture + DDD, EF Core |
| Frontend     | Angular 19 (Angular Material)                                      |
| Database     | SQL Server 2022                                                    |
| Auth         | Keycloak 24 (OIDC) with **Google** as an upstream identity provider |
| Infra        | Docker + Docker Compose, GitHub Actions CI                        |

---

## Prerequisites

- **Docker** and **Docker Compose** (Docker Desktop, or Docker Engine + the
  Compose v2 plugin — invoked as `docker compose`).
- **Node.js 20+** and npm (for the Angular frontend).
- *(Optional)* **.NET 6 SDK** — only needed to run the backend tests locally.

---

## Step 1 — Create Google OAuth credentials

Keycloak federates login to Google, so you need an OAuth 2.0 client.

1. Go to the **[Google Cloud Console](https://console.cloud.google.com/)**.
2. **Create or select a project** (top project picker).
3. Open **APIs & Services → OAuth consent screen**:
   - Choose **External** and create it.
   - Fill in the required app name / support email.
   - Under **Test users**, add your own Google email (so you can log in while the
     consent screen is in "Testing" mode).
4. Open **APIs & Services → Credentials → Create Credentials → OAuth client ID**.
5. **Application type:** select **Web application**.
6. Under **Authorized redirect URIs**, add this exact string:
   ```
   http://localhost:8080/realms/fundo/broker/google/endpoint
   ```
   > Google only accepts `https://` or `http://localhost` redirect URIs — that is
   > why the whole stack uses `localhost` for Keycloak. Match it exactly (no
   > trailing slash) to avoid a `redirect_uri_mismatch` error.
7. Click **Create** and copy the **Client ID** and **Client secret**.

---

## Step 2 — Configure environment variables

Copy the example file and paste your credentials:

```bash
cp .env.example .env
```

Edit `.env`:

- `GOOGLE_CLIENT_ID` / `GOOGLE_CLIENT_SECRET` — from Step 1.
- `MSSQL_SA_PASSWORD` — choose a **strong** password (SQL Server 2022 requires at
  least 8 characters using 3 of: uppercase, lowercase, digits, symbols).
- `KEYCLOAK_ADMIN` / `KEYCLOAK_ADMIN_PASSWORD` — Keycloak admin console login
  (defaults `admin` / `admin` are fine for local dev).

> `.env` is gitignored and must **never** be committed. Keep `.env.example` tracked.

---

## Step 3 — How the Keycloak URLs work (no action needed)

There is **nothing to change in your hosts file**. Everything the browser does
points at `http://localhost:8080` (which is also the only host Google accepts as a
redirect target). The API validates the resulting tokens by fetching Keycloak's
signing keys over the internal Docker network (`http://keycloak:8080`, via
`Keycloak__MetadataAddress`) while still checking the public `localhost` issuer
(`Keycloak__Authority`). That keeps the issuer consistent with zero manual setup.

---

## Step 4 — Run the whole stack

From the repo root, a single command brings up **everything** — frontend, API,
Keycloak and the database:

```bash
docker compose up -d --build
```

This starts five services:

1. `keycloak-config` — renders the realm template (injecting your Google secrets)
   and exits.
2. `sqlserver` — SQL Server 2022; the stack waits until its healthcheck passes.
3. `keycloak` — imports the `fundo` realm.
4. `api` — the .NET 6 Web API.
5. `frontend` — the Angular 19 app, built and served by nginx.

Wait until the containers report healthy/running (`docker compose ps`). Then open:

- **Frontend (the app):** <http://localhost:4200>
- **API / Swagger:** <http://localhost:5080/swagger>
- **Keycloak admin console:** <http://localhost:8080> (log in with your
  `KEYCLOAK_ADMIN` / `KEYCLOAK_ADMIN_PASSWORD`).

---

## Step 5 — (Optional) Frontend in dev mode

The frontend is already running at <http://localhost:4200> from Step 4. You only
need this step if you want hot-reload while changing the Angular code:

```bash
cd frontend
npm install
npm start
```

The Angular dev server also runs at **<http://localhost:4200>** (already
allow-listed by the API's CORS policy) — stop the `frontend` container first to
free the port (`docker compose stop frontend`).

---

## Step 6 — Log in

1. Open <http://localhost:4200>.
2. Click **Login with Google**. You are redirected to Keycloak, which transparently
   forwards you to Google; after consent you return to the app, authenticated.
3. **No Google account / offline?** Use the built-in fallback user:
   - **Username:** `demo`
   - **Password:** `demo`

---

## Running the tests

With the .NET 6 SDK installed:

```bash
cd backend/src
dotnet test
```

To produce a coverage report (Cobertura XML, the same as CI):

```bash
dotnet test --collect:"XPlat Code Coverage"
```

The same suite runs in CI on every push / PR to `main` via
[`.github/workflows/backend-ci.yml`](./.github/workflows/backend-ci.yml). The
Release build also runs the **FUNDO001** analyzer and the architecture tests, so
the build fails if a read-side query ever touches the write `DbContext`.

---

## Troubleshooting

| Symptom | Cause & fix |
| --- | --- |
| **401 / "invalid issuer" from the API after logging in** | Open the app at `http://localhost:4200` so Keycloak issues tokens for `http://localhost:8080`. The API checks `Keycloak__Authority` (public `localhost` issuer) and fetches keys via `Keycloak__MetadataAddress` (internal `keycloak:8080`); both are set in `docker-compose.yml`. |
| **`sqlserver` keeps restarting / unhealthy** | `MSSQL_SA_PASSWORD` is too weak. Use 8+ chars with upper + lower + digit + symbol, then `docker compose up -d --force-recreate sqlserver`. |
| **Apple Silicon (M1/M2/M3): `platform ... does not match` warning, or SQL Server won't start** | Expected — SQL Server has no arm64 image and runs under emulation (the compose file already pins `platform: linux/amd64`). Enable Docker Desktop → Settings → General → **Use Rosetta for x86/amd64 emulation**. If it's still unstable, swap to the native arm64, SQL Server-compatible engine: set the `sqlserver` image to `mcr.microsoft.com/azure-sql-edge:latest` and remove the `platform:` line. |
| **`redirect_uri_mismatch` from Google** | The redirect URI in the Google client must be exactly `http://localhost:8080/realms/fundo/broker/google/endpoint` (no trailing slash). Re-check Step 1.6. |
| **Port already in use (1433 / 5080 / 8080 / 4200)** | Another process owns the port. Stop it, or change the host-side port mapping in `docker-compose.yml` (and re-run). |
| **Realm changes not picked up** | The realm is rendered into a named volume on first run. After editing `infra/keycloak/realm-fundo.template.json` (or your Google secrets), recreate it: `docker compose down -v && docker compose up -d --build`. |
| **`docker compose` not found** | You have the old standalone `docker-compose`. Install the Compose v2 plugin or substitute `docker-compose` for `docker compose`. |

---

## Project layout

```
.
├── backend/
│   ├── Dockerfile                 # multi-stage build for the .NET 6 API
│   └── src/
│       ├── src.sln
│       ├── .dockerignore
│       ├── Fundo.Applications.WebApi/
│       ├── Fundo.Abstractions/
│       └── Fundo.Services.Tests/
├── frontend/                      # Angular 19 SPA
├── infra/
│   └── keycloak/
│       └── realm-fundo.template.json   # Keycloak realm export (with ${...} secrets)
├── .github/workflows/backend-ci.yml
├── docker-compose.yml
├── .env.example
├── ARCHITECTURE.md
└── README.md
```
