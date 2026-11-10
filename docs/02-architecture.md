# 02 — System Architecture Specification

> **Source of Truth:** Derived from `c4/1..3.drawio` and `записка.docx` (§3.1–3.2).

---

## 1. Architectural Style: Hybrid Modular Monolith + Satellites

The platform avoids the distributed-transaction complexity of pure microservices for core financial/bidding operations while isolating long-lived WebSocket connections and background timer jobs into dedicated satellite services:

1. **Core API (`CoreApi`)** — Modular Monolith built with **Clean Architecture** and **4 Bounded Contexts** (`Identity`, `Catalog`, `Bidding`, `Billing`), sharing a single PostgreSQL instance with **separate logical schemas** (`identity`, `catalog`, `bidding`, `billing`).
2. **Notification Service (`NotificationService`)** — Stateless ASP.NET Core + **SignalR** satellite maintaining WebSocket connections and consuming RabbitMQ events.
3. **Auction Worker (`AuctionWorker`)** — Dedicated `.NET Worker Service` polling for expired `Active` lots, executing settlement, creating invoices, and publishing `AuctionEndedEvent`.

---

## 2. C4 Level 1 — System Context Diagram

```mermaid
flowchart LR
    Buyer["Покупець / Buyer<br/>[Person]"]
    Seller["Продавець / Seller<br/>[Person]"]
    Platform["Internet Auction Platform<br/>[Software System]"]
    Gateway["Payment Gateway<br/>[External / Simulated System]"]

    Buyer -- "Browses lots, places bids,<br/>pays invoices (HTTPS / WSS)" --> Platform
    Seller -- "Creates lots, configures params,<br/>ships items (HTTPS)" --> Platform
    Platform -- "Initiates tokenized charges,<br/>verifies status (HTTPS REST)" --> Gateway
    Gateway -- "Sends async payment result<br/>(Webhook HTTPS)" --> Platform
```

---

## 3. C4 Level 2 — Container Diagram

```mermaid
flowchart TB
    Buyer["Buyer [Person]"]
    Seller["Seller [Person]"]
    Gateway["Payment Gateway [External]"]

    subgraph System["Internet Auction Platform"]
        Web["Web Application<br/>[Angular SPA + Tailwind CSS]"]
        CoreApi["Core API Application<br/>[ASP.NET Core .NET 10 Modular Monolith]"]
        Notify["Notification Service<br/>[ASP.NET Core + SignalR]"]
        Worker["Auction Worker<br/>[.NET Worker Service]"]
        Db[("Main Database<br/>[PostgreSQL 16]")]
        Broker[["Message Broker<br/>[RabbitMQ]"]]
    end

    Buyer -- "HTTPS" --> Web
    Seller -- "HTTPS" --> Web
    Buyer -- "WSS (SignalR)" --> Notify
    Web -- "REST / JSON" --> CoreApi
    CoreApi -- "EF Core / SQL" --> Db
    Worker -- "EF Core / SQL" --> Db
    CoreApi -- "AMQP (BidPlaced, AuctionExtended, InvoiceCreated)" --> Broker
    Worker -- "AMQP (AuctionEnded, InvoiceCreated)" --> Broker
    Broker -- "AMQP Consume" --> Notify
    CoreApi -- "HTTPS REST" --> Gateway
    Gateway -- "Webhook" --> CoreApi
```

---

## 4. C4 Level 3 — Core API Component Diagram

```mermaid
flowchart TB
    Web["Web Application<br/>[Angular SPA]"]
    Broker[["Message Broker<br/>[RabbitMQ]"]]
    Db[("PostgreSQL 16<br/>Schemas: identity, catalog, bidding, billing")]

    subgraph CoreApi["Core API Application [ASP.NET Core]"]
        Controllers["API Controllers & Middleware<br/>[Auth, Lots, Bids, Billing, Webhooks]"]
        Identity["Identity Module<br/>[Auth, JWT, Profile, Wallet]"]
        Catalog["Catalog Module<br/>[Lots CRUD, Media, Search, Hot Ranking]"]
        Bidding["Bidding Module<br/>[Bid Engine, Proxy Bids, Soft Close, xmin]"]
        Billing["Billing Module<br/>[Invoices, Gateway Client, Escrow]"]
    end

    Web -- "REST / JSON" --> Controllers
    Controllers --> Identity
    Controllers --> Catalog
    Controllers --> Bidding
    Controllers --> Billing

    Bidding -- "Contract: verify lot & seller" --> Catalog
    Bidding -- "Contract: hold/release funds" --> Identity
    Billing -- "Contract: get winner & lot" --> Bidding
    Billing -- "Contract: credit seller wallet" --> Identity

    Identity -- "EF Core (schema: identity)" --> Db
    Catalog -- "EF Core (schema: catalog)" --> Db
    Bidding -- "EF Core (schema: bidding)" --> Db
    Billing -- "EF Core (schema: billing)" --> Db

    Bidding -- "AMQP Publish" --> Broker
    Billing -- "AMQP Publish" --> Broker
```

---

## 5. Clean Architecture & Module Boundary Rules

Each Bounded Context (`Identity`, `Catalog`, `Bidding`, `Billing`) is organized into 4 projects:

| Layer | Responsibility | Allowed Dependencies |
| :--- | :--- | :--- |
| **`*.Domain`** | Entities, Value Objects, Enums, Domain Events, Domain Exceptions | `BuildingBlocks.Domain` only (zero EF/ASP.NET dependencies) |
| **`*.Contracts`** | Public DTOs, Integration Events, Cross-Module Query/Command Interfaces | `BuildingBlocks.Contracts` only |
| **`*.Application`** | Use Case Handlers, Validators (FluentValidation), Service Logic | Own `Domain`, Own `Contracts`, other modules' `Contracts`, `BuildingBlocks.Application` |
| **`*.Infrastructure`** | EF Core `DbContext` + Configurations, Repositories, RabbitMQ, File Storage, Gateway Client | Own `Application`, Own `Domain`, Own `Contracts`, `BuildingBlocks.Infrastructure` |

**Strict Isolation Rule:** Module `A` must **never** reference Module `B`'s `Domain`, `Application`, or `Infrastructure` assemblies—only `B.Contracts`.

---

## 6. Docker Compose Container Topology

| Service Name | Image / Build | Internal Port | Host Port | Purpose |
| :--- | :--- | :--- | :--- | :--- |
| `postgres` | `postgres:16-alpine` | `5432` | `5432` | Primary relational database |
| `rabbitmq` | `rabbitmq:3.13-management-alpine` | `5672` / `15672` | `5672` / `15672` | AMQP broker + management UI |
| `core-api` | `./backend/src/CoreApi/Dockerfile` | `8080` | `5000` | Modular Monolith REST API + Swagger |
| `notification-service` | `./backend/src/NotificationService/Dockerfile` | `8080` | `5001` | SignalR WebSocket Hub |
| `auction-worker` | `./backend/src/AuctionWorker/Dockerfile` | — | — | Background timer & settlement worker |
| `frontend` | `./frontend/Dockerfile` | `80` | `4200` | Nginx serving Angular SPA (with `/api` & `/hubs` proxy option) |

---

## 7. Architecture Decision Records (ADRs)

- **ADR-001 — Modular Monolith + Satellites over Pure Microservices:** Keeps bid validation, wallet holds, and price updates inside a single ACID PostgreSQL transaction without distributed sagas, while offloading WebSocket fan-out and timer polling to `NotificationService` and `AuctionWorker`.
- **ADR-002 — Optimistic Concurrency (`xmin`) over Pessimistic Row Locking:** Uses PostgreSQL's built-in `xmin` system column via EF Core `UseXminAsConcurrencyToken()` on `catalog.lots` to support up to 1,000 req/s without `SELECT FOR UPDATE` lock contention. Conflicts return HTTP `409 Conflict` with the latest price.
- **ADR-003 — Separate PostgreSQL Schemas + `JSONB`:** Enforces logical module ownership (`identity`, `catalog`, `bidding`, `billing`) in one database while allowing flexible category-specific item metadata in `catalog.lots.attributes` (`jsonb`).
- **ADR-004 — RabbitMQ + SignalR for Real-Time Fan-Out:** `CoreApi` and `AuctionWorker` publish domain events to `auction.events` exchange; `NotificationService` consumes them and pushes to SignalR lot groups (`lot:{lotId}`) and user groups (`user:{userId}`).
- **ADR-005 — Simulated PCI-DSS Payment Gateway with Webhooks & Escrow:** Raw card numbers/CVVs are never persisted by `CoreApi`. A built-in mock gateway adapter tokenizes card submissions, immediately invokes the signed `/api/v1/webhooks/payments` endpoint, and transitions invoices to `PaidInEscrow` until delivery is confirmed.
- **ADR-006 — Bilingual EN/UK Angular Signal i18n:** Uses a lightweight Signal-based `I18nService` loading `en.json` and `uk.json` with a header switcher persisted in `localStorage`, ensuring zero page reloads when switching languages.
