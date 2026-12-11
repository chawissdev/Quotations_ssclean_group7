# Quotation Management Web Application

![Angular](https://img.shields.io/badge/Angular-18-DD0031?style=flat&logo=angular&logoColor=white)
![.NET](https://img.shields.io/badge/.NET-8.0-512BD4?style=flat&logo=dotnet&logoColor=white)
![PostgreSQL](https://img.shields.io/badge/PostgreSQL-Supabase-3ECF8E?style=flat&logo=supabase&logoColor=white)
![Docker](https://img.shields.io/badge/Docker-Multi--Stage-2496ED?style=flat&logo=docker&logoColor=white)
![Render](https://img.shields.io/badge/Deployed-Render-46E3B7?style=flat&logo=render&logoColor=black)

A full-stack **Quotation Management Web Application** built with **Angular 18**, **C# / .NET 8 (Clean Architecture + CQRS)**, and **PostgreSQL (Supabase)** during the Soft Square 1999 Summer Internship (Group 7).

**Live Demo:** [https://ssclean-group7.onrender.com](https://ssclean-group7.onrender.com)  
> *Note: Hosted on Render Free Tier — the first load after inactivity may take 30–50 seconds to wake up.*

---

## Screenshots

### Customer Registration (`QORT03`)
![Customer Registration](docs/images/customer-registration.png)

### Price List Management & Approval Status (`QORT05`)
![Price List Management](docs/images/price-list.png)

---

## Core Modules

The system manages the end-to-end quotation workflow across **4 core modules**, including create, approval, and revision request flows:

| Module | Program Codes | Key Capabilities |
| :--- | :--- | :--- |
| **1. Customer Registry** | `QORT03`, `QORT04` | Register and manage customer profiles; submit and approve customer records |
| **2. Pricing & Price Lists** | `QORT05`, `QORT06`, `QORT07` | Maintain standard prices & price lists; approval workflow and price change requests |
| **3. Promotions** | `QORT09`, `QORT10`, `QORT11` | Create promotions, approve promotions, and manage promotion revision requests |
| **4. Quotations** | `QODT01` | Create and revise domestic quotations with printable quotation output (`/qo/quotation-print`) |

---

## Tech Stack & Architecture

- **Frontend:** Angular 18, TypeScript, PrimeNG, Angular Material, RxJS, Route Resolvers & `CanDeactivate` Guards
- **Backend:** C# / .NET 8 (ASP.NET Core), Clean Architecture, CQRS with **MediatR**, **Entity Framework Core**, **Dapper**, **AutoMapper**
- **Database:** PostgreSQL hosted on **Supabase**
- **Deployment:** Multi-stage **Docker** container (builds both Angular SPA and .NET 8 API) deployed on **Render**

---

## Project Structure

```text
ssclean-group7/
├── Domain/                # Core entities, enums, and domain models
├── Application/           # CQRS Commands, Queries, DTOs, and MediatR handlers
│   └── Features/
│       ├── QORT03–QORT04/ # Customer Registry & Approval
│       ├── QORT05–QORT07/ # Standard Price, Price List & Change Requests
│       ├── QORT09–QORT11/ # Promotions, Approval & Revisions
│       └── QODT01/        # Domestic Quotations
├── Infrastructure/        # Cross-cutting services, middleware, SignalR hubs
├── Persistense/           # EF Core DbContext, Dapper, Npgsql (PostgreSQL)
├── Web/                   # ASP.NET Core API controllers & SPA host
│   └── ClientApp/         # Angular 18 frontend application
├── Dockerfile             # Multi-stage build (Node 20 + .NET 8)
└── Clean.sln              # Visual Studio solution
```

---

## Getting Started (Local Development)

### Prerequisites
- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0)
- [Node.js 20+](https://nodejs.org/)
- PostgreSQL database (local or Supabase)

### 1. Configure Database Connection
Create `Web/appsettings.Development.json` (do **not** commit credentials) or set an environment variable:

```json
{
  "ConnectionStrings": {
    "SQL": "Host=<host>;Port=5432;Database=postgres;Username=<user>;Password=<password>;SSL Mode=Require;Trust Server Certificate=true"
  },
  "Configuration": {
    "IdentityUrl": "https://localhost:5001",
    "WebUrl": "http://localhost:4200"
  }
}
```

### 2. Run Backend (.NET 8)
```bash
dotnet run --project Web/Web.csproj
```
*(Or open `Clean.sln` in Visual Studio and set `Web` as the startup project.)*

### 3. Run Frontend (Angular 18)
```bash
cd Web/ClientApp
npm install
npm start
```
The Angular dev server runs at `http://localhost:4200`.

---

## Docker & Render Deployment

The included `Dockerfile` builds both the Angular production bundle and the .NET 8 API into a single image.

### Required Environment Variables
| Variable | Description |
| :--- | :--- |
| `ConnectionStrings__SQL` | PostgreSQL / Supabase connection string |
| `ASPNETCORE_URLS` | Listening port (e.g., `http://+:10000` on Render) |
| `DevIdentity__Enabled` | Set to `true` to enable built-in demo/dev login |
| `Configuration__IdentityUrl` | Public base URL (e.g., `https://ssclean-group7.onrender.com`) |
| `Configuration__WebUrl` | Public base URL (e.g., `https://ssclean-group7.onrender.com`) |

```bash
docker build -t ssclean-group7 .
docker run -d -p 8080:8080 \
  -e ASPNETCORE_URLS="http://+:8080" \
  -e ConnectionStrings__SQL="<your-postgres-connection-string>" \
  -e DevIdentity__Enabled="true" \
  -e Configuration__IdentityUrl="http://localhost:8080" \
  -e Configuration__WebUrl="http://localhost:8080" \
  ssclean-group7
```
