# Internet Auction Platform (`auction-app`)

> **Coursework Project:** *Веб-застосунок для організації інтернет аукціонів* (KPI FICT, Department of Informatics and Software Engineering, 2026)  
> **Model:** Real-time English Auction with **Soft Close** anti-sniping, **Proxy Bidding** (auto-bidding), **Optimistic Concurrency**, and **Escrow Settlement**.

---

## Architecture Overview

The system uses a **Hybrid Modular Monolith + Satellites** architecture:

- **Web Application (`frontend/`)**: Angular SPA with Tailwind CSS, bilingual **English / Ukrainian (`en` / `uk`)** UI switcher, and SignalR real-time updates.
- **Core API (`backend/src/CoreApi`)**: ASP.NET Core (.NET 10) Modular Monolith structured with **Clean Architecture** across four Bounded Contexts (`Identity`, `Catalog`, `Bidding`, `Billing`).
- **Notification Service (`backend/src/NotificationService`)**: Dedicated ASP.NET Core + SignalR WebSocket service consuming RabbitMQ domain events and pushing real-time updates to connected clients.
- **Auction Worker (`backend/src/AuctionWorker`)**: Dedicated .NET Worker Service monitoring auction end timestamps, closing expired lots, triggering invoice creation, and publishing `AuctionEndedEvent`.
- **PostgreSQL 16**: Primary ACID/MVCC relational database with **separate logical schemas** (`identity`, `catalog`, `bidding`, `billing`), `JSONB` extensible lot attributes, and `xmin` optimistic concurrency tokens.
- **RabbitMQ**: AMQP message broker decoupling `CoreApi` and `AuctionWorker` from `NotificationService`.

---

## Technology Stack

| Layer | Technology |
| :--- | :--- |
| **Backend Runtime** | .NET 10.0 (`C#`), ASP.NET Core Web API |
| **Real-Time** | SignalR (WebSockets with automatic reconnect) |
| **Data Access** | Entity Framework Core 10 (`Npgsql.EntityFrameworkCore.PostgreSQL`) |
| **Database** | PostgreSQL 16 (MVCC, `xmin`, `JSONB`, GIN full-text search) |
| **Messaging** | RabbitMQ (AMQP) |
| **Frontend** | Angular (Standalone Components + Signals), Tailwind CSS, EN/UK i18n |
| **Logging** | Serilog (Console + rolling `.log` files) |
| **Testing** | xUnit, FluentAssertions, Testcontainers / PostgreSQL |
| **Containers** | Docker & Docker Compose |

---

## Planned Repository Layout

```text
auction-app/
├── README.md
├── .gitignore
├── docker-compose.yml
├── global.json                        # Pins .NET 10.0 SDK
├── docs/                              # Authoritative engineering documentation
└── backend/
    ├── AuctionPlatform.slnx           # Modern XML solution file
    └── src/
        ├── BuildingBlocks/
        ├── Modules/
        │   ├── Identity/
        │   ├── Catalog/
        │   ├── Bidding/
        │   └── Billing/
        ├── CoreApi/
        ├── NotificationService/
        └── AuctionWorker/
    └── tests/
├── frontend/                          # Angular SPA + Tailwind CSS
```

---

## Quickstart (Once Implemented)

```bash
# Copy environment template
cp .env.example .env

# Start full stack (PostgreSQL, RabbitMQ, CoreApi, NotificationService, AuctionWorker, Angular Web)
docker compose up --build
```

Default local endpoints:
- **Web App (Angular)**: `http://localhost:4200`
- **Core API (REST + Swagger)**: `http://localhost:5000`
- **Notification Service (SignalR)**: `http://localhost:5001/hubs/auction`
- **RabbitMQ Management UI**: `http://localhost:15672`

---

## Engineering Documentation (`docs/`)

| Document | Scope |
| :--- | :--- |
| [01-requirements-and-traceability.md](docs/01-requirements-and-traceability.md) | Actors (`A-01`–`A-04`), Use Cases (`UC-01`–`UC-18`), `FR`/`NFR` tables, BPMN 2.0 mappings, Traceability Matrix |
| [02-architecture.md](docs/02-architecture.md) | C4 Levels 1–3 diagrams, Clean Architecture rules, Satellite services, Docker topology, ADRs |
| [03-domain-algorithms.md](docs/03-domain-algorithms.md) | Lot lifecycle state machine, Soft Close, Proxy Bidding, `xmin` Optimistic Concurrency, Hot Lots ranking, Escrow |
| [04-database-schema.md](docs/04-database-schema.md) | Full PostgreSQL ER diagram, schemas (`identity`, `catalog`, `bidding`, `billing`), columns, constraints, indexes |
| [05-api-and-realtime-contracts.md](docs/05-api-and-realtime-contracts.md) | REST `/api/v1/*` endpoints, DTOs, `ProblemDetails`, SignalR Hub, RabbitMQ events, Payment Webhook |
| [06-security-and-validation.md](docs/06-security-and-validation.md) | JWT auth, password hashing, CORS, SQLi/XSS/CSRF defenses, file upload validation, PCI-DSS boundary, logging |
| [07-frontend-specification.md](docs/07-frontend-specification.md) | All 8 Angular screens, EN/UK i18n switcher, Tailwind layout, SignalR sync, server-clock timers |
| [08-testing-and-verification.md](docs/08-testing-and-verification.md) | Unit tests, concurrent bidding integration tests, and End-to-End Control Example |
