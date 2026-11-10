# 01 — Requirements & Traceability Specification

> **Source of Truth:** Derived from `тз.docx`, `записка.docx` (§1.3, §2.1–2.3), `usecases/usecases.drawio`, `bpmn/file1..3.bpmn`, and `wireframes/*.html`.

---

## 1. System Actors (`A-01` – `A-04`)

| Actor ID | Name | Description |
| :--- | :--- | :--- |
| **A-01** | **Seller (Продавець)** | Registered user who creates auction lots, configures pricing/duration, uploads media, and ships sold items upon payment confirmation. |
| **A-02** | **Buyer (Покупець)** | Registered user who browses/searches lots, places manual or proxy bids, triggers Buy-Now, pays invoices, and confirms delivery. |
| **A-03** | **System (Система)** | Internal auction engine, timer worker, notification dispatcher, and ranking calculator. |
| **A-04** | **Payment Gateway (Платіжний шлюз)** | External (or simulated PCI-DSS) payment processor that tokenizes card details, processes charges, and sends asynchronous webhook confirmations. |

> **Note:** A single authenticated user account may act as both **Seller** and **Buyer** (e.g., selling one lot while bidding on another), except a user **cannot** bid on or buy their own lot.

---

## 2. Use Cases (`UC-01` – `UC-18`)

| UC ID | Name | Primary Actors | Trigger | Pre-Conditions | Main Flow Summary | Extensions / Notes | Post-Condition |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| **UC-01** | Register in System | A-01, A-02 | User clicks "Register" | Unauthenticated | Enter email, name, password → Server validates uniqueness & password complexity → Hashes password & stores user | — | Account created; user can log in |
| **UC-02** | Authenticate (Sign In) | A-01, A-02 | User submits credentials | Account exists (UC-01) | Submit email + password → Verify hash → Issue JWT access token | — | User authenticated with JWT |
| **UC-03** | Manage Profile | A-01, A-02 | Navigate to Profile Dashboard | Authenticated (UC-02) | View/edit personal details, change password, top-up virtual balance, view active bids/lots | — | Profile/balance updated in DB |
| **UC-04** | Create Lot | A-01 | Click "Create Lot" | Authenticated (UC-02) | Initiate creation → Execute UC-05 → Execute UC-06 → Execute UC-07 | — | Lot saved as `Active` (or `Scheduled`), timer active |
| **UC-05** | Fill Item Details & Upload Media | A-01 | Open Create Lot form | Inside UC-04 | Enter title, description, category, condition, JSONB attributes → Upload `.jpg/.jpeg/.png/.webp` (≤ 5 MB) | — | Text & media validated and staged |
| **UC-06** | Set Auction Parameters | A-01 | Configure pricing/time block | Inside UC-04 | Set start price, bid step, duration/end date, optional reserve price & Buy-Now price, Soft Close flag | — | Auction parameters fixed |
| **UC-07** | Validate Lot Data | A-03 | Click "Publish Lot" | Inside UC-04 (fields filled) | Validate required fields, positive prices, valid dates, media constraints; return errors or persist | — | Lot validated and published |
| **UC-08** | Place Bid | A-02 | Enter bid amount & confirm | Authenticated (UC-02), Lot `Active` | Submit bid request → Execute UC-09 | — | Bid accepted or rejected |
| **UC-09** | Process Bid | A-03 | Bid request received (UC-08) | Lot `Active` | Verify `Active` status, `amount >= minNextBid`, user != seller, sufficient balance/hold → Atomic `xmin` update of price & leader → Check Soft Close (UC-10) → Dispatch UC-16 | **Extends to UC-10** if `Δt < 5 min` and Soft Close enabled | Price updated, new leader recorded, events emitted |
| **UC-10** | Extend Auction Time (Soft Close) | A-03 | Successful bid with `Δt < 5 min` | `SoftCloseEnabled == true` | Shift `EndsAt = T_now + 5 minutes` | — | `EndsAt` updated and broadcast |
| **UC-11** | Configure Auto-Bidding (Proxy Bid) | A-02 | Enter max bid limit & activate | Authenticated (UC-02), Lot `Active` | Validate `maxAmount` & balance → Store/update proxy limit → Immediately resolve against current price/competing proxies via UC-09 | — | Auto-bid agent active for lot |
| **UC-12** | Calculate Lot Popularity | A-03 | Bid placed, view recorded, or periodic refresh | — | Compute interest score `S` from bids, views, and time remaining | — | Hot Lots ranking updated |
| **UC-13** | Close Auction | A-03 | `EndsAt <= T_now` | Lot `Active` | Lock further bids → Set status `Ended` → If `BidsCount == 0` or `CurrentPrice < ReservePrice` → `Unsold` + UC-16; else → `Sold` + UC-14 | — | Auction closed; winner or `Unsold` determined |
| **UC-14** | Create Invoice | A-03 | Auction closed with winner (UC-13 or Buy-Now) | Lot has winning bid | Calculate final bid + platform fee → Create `Unpaid` invoice → Emit UC-16 with payment link | — | Invoice awaiting payment |
| **UC-15** | Pay for Lot | A-02 | Click "Pay Now" on invoice | Authenticated (UC-02), Winner with `Unpaid` invoice | Review order summary → Enter card details (tokenized) → Trigger UC-17 | — | Payment succeeded or failed |
| **UC-16** | Send Notification | A-03 | Triggered by UC-09, UC-10, UC-13, UC-14 | — | Format contextual payload → Push via SignalR WebSocket (and log/persist notification) | — | Connected clients updated in real time |
| **UC-17** | Process Payment | A-04, A-03 | Payment request from UC-15 | Invoice `Unpaid` | Gateway processes tokenized charge → Webhook confirms success → Hold funds in Escrow (`PaidInEscrow`) | **Extends to UC-18** on payment success | Invoice marked `PaidInEscrow` |
| **UC-18** | Provide Delivery Instructions & Release Funds | A-03, A-01, A-02 | Payment succeeds (UC-17) | Funds in Escrow | Notify Seller with shipping instructions → Seller marks `Shipped` → Buyer confirms receipt → Release Escrow funds to Seller (`Completed`) | — | Sale `Completed`; funds transferred |

---

## 3. Functional Requirements (`FR-1` – `FR-4-7`)

### 3.1 Core Functional Requirements (from `записка.docx` Tables 2.19–2.20)

| FR ID | Name | Description | Priority | Risk |
| :--- | :--- | :--- | :--- | :--- |
| **FR-1** | Account Management | Create and manage buyer and seller user accounts. | Very High | Medium |
| **FR-1-1** | User Registration & Auth | Register with unique email & password, authenticate via JWT, and log out safely. | Very High | Medium |
| **FR-1-2** | User Profile Management | View/edit personal details, change password, manage virtual wallet balance/holds. | Medium | Low |
| **FR-2** | Lot Management | Create, validate, and publish auction lots. | Very High | Medium |
| **FR-2-1** | Item Metadata Input | Form for title, description, category, item condition, and extensible attributes. | High | Low |
| **FR-2-2** | Media Upload & Validation | Upload `.jpg`, `.jpeg`, `.png`, `.webp` images (≤ 5 MB each) with format/size checks. | High | Medium |
| **FR-2-3** | Auction Parameter Setup | Configure starting price, bid step, duration/end date, optional reserve price & Buy-Now price. | Very High | Medium |
| **FR-2-4** | Lot Validation & Publishing | Validate completeness/correctness, persist as `Active`, start countdown, notify seller. | High | Medium |
| **FR-3** | Bidding Execution | Real-time bidding engine supporting high concurrency. | Very High | Very High |
| **FR-3-1** | Receive Bid Request | Accept bid amount from authenticated buyer on an active lot page. | Very High | High |
| **FR-3-2** | Validate Status, Amount & Balance | Verify lot is `Active`, `amount >= currentPrice + step` (or `>= startPrice` for first bid), user is not seller, and balance/hold is sufficient. | Very High | Very High |
| **FR-3-3** | Lock Leader & Update Price | Atomically update current price and leader ID in PostgreSQL using optimistic concurrency. | Very High | Very High |
| **FR-3-4** | Soft Close Time Extension | Automatically extend `EndsAt` by `+5 min` when a valid bid arrives with `< 5 min` left. | High | Medium |
| **FR-3-5** | Real-Time Price & Outbid Push | Notify previous leader of outbid and broadcast new price/timer to all lot subscribers via SignalR. | Very High | High |
| **FR-3-6** | Proxy Bidding (Auto-Bid) | Store buyer's max limit and automatically counter-bid by minimum step up to limit. | Medium | High |
| **FR-3-7** | Hot Lots Ranking Algorithm | Rank lots by interest metric `S` combining bids, views, and urgency (`EndsAt - Now`). | Medium | Low |
| **FR-4** | Auction Settlement & Billing | Automatic auction closure, invoicing, and escrow payment lifecycle. | Very High | High |
| **FR-4-1** | Lock Bids & Close on Timer | When timer expires, block new bids and transition lot to `Ended`. | Very High | Medium |
| **FR-4-2** | Determine Winner or Unsold | Check bids & reserve price; mark `Unsold` if none/unmet, otherwise `Sold`. | High | Low |
| **FR-4-3** | Generate Invoice | Create electronic invoice for winning bidder (final bid + platform fee). | High | Medium |
| **FR-4-4** | Send Settlement Notifications | Notify winner with payment link and seller with auction outcome. | Medium | Low |
| **FR-4-5** | Payment Processing & Escrow Hold | Process tokenized payment via gateway, hold funds in escrow, mark invoice `PaidInEscrow`. | Very High | High |
| **FR-4-6** | Seller Delivery Instructions | Provide shipping instructions to seller after payment confirmation (`Shipped`). | High | Low |
| **FR-4-7** | Escrow Funds Release | Release escrowed funds to seller upon buyer delivery confirmation (`Completed`). | Very High | High |

### 3.2 Catalog Search & Filtering Requirements (from `тз.docx` §4.1.4)

| FR ID | Name | Description |
| :--- | :--- | :--- |
| **FR-2-5** | Full-Text Search | Keyword search across lot title and description. |
| **FR-2-6** | Multi-Criteria Filtering | Filter by category, status (`Active`, `Scheduled`/`Upcoming`, `Ended`), and price range (`minPrice`–`maxPrice`). |
| **FR-2-7** | Sorting & Pagination | Sort by `currentPrice` (asc/desc), `endsAt`, `bidsCount`, `createdAt`, or `popularityScore`; paginate results. |

---

## 4. Non-Functional Requirements (`NFR-1` – `NFR-9`, ISO/IEC 25010)

| NFR ID | Category | Name | Acceptance Criterion |
| :--- | :--- | :--- | :--- |
| **NFR-1** | Performance | Real-time update latency | WebSocket (`SignalR`) price/timer updates delivered within **≤ 200 ms** for 95% of requests. |
| **NFR-2** | Performance | Bid processing throughput | Support up to **1,000 concurrent bid requests/sec** without DB table/row locks via optimistic concurrency (`xmin`). |
| **NFR-3** | Scalability | Peak load handling | Handle **10,000 concurrent active WebSocket connections** in `NotificationService` without response degradation. |
| **NFR-4** | Security | Credential protection | Passwords hashed with salted cryptographic KDF; JWT (`Authorization: Bearer`) for stateless auth. |
| **NFR-5** | Security | Transaction & transport safety | TLS 1.2+ in production; zero raw card storage (PCI-DSS boundary via tokenized gateway + webhooks). |
| **NFR-6** | Reliability | Platform availability | Target **≥ 99.9%** uptime with automatic SignalR reconnection and state resynchronization. |
| **NFR-7** | Reliability | Data consistency | PostgreSQL **MVCC** and **ACID** transactions guarantee financial and bid history integrity. |
| **NFR-8** | Maintainability | Architectural isolation | **Clean Architecture** layers (`Domain`, `Application`, `Infrastructure`) per Bounded Context for unit testability. |
| **NFR-9** | Maintainability | Technology stack | Backend on **C# / .NET 10 / ASP.NET Core**; frontend on **Angular SPA**; **PostgreSQL 14+**; **RabbitMQ**. |

---

## 5. BPMN 2.0 Business Process Alignment

1. **Process 1 — Lot Creation (`bpmn/file1.bpmn`)**:
   - *Seller* clicks Create Lot → fills item metadata → uploads media (≤ 5 MB) → sets pricing & duration → *System* validates → *Gateway (`Valid?`)*: if No → return validation errors; if Yes → save & publish as `Active`.
2. **Process 2 — Bidding Process (`bpmn/file2.bpmn`)**:
   - *Buyer* submits bid → *System* checks `Active?` → checks `Amount >= Price + Step` & balance → *System* atomically updates price/leader (and resolves Proxy Bids) → *Gateway (`Time < 5 min?`)*: if Yes → extend `+5 min` (Soft Close) → notify all participants via SignalR.
3. **Process 3 — Auction Settlement (`bpmn/file3.bpmn`)**:
   - Timer expires → *System* closes auction (`Ended`) → *Gateway (`Has valid winner?`)*: if No → mark `Unsold` & notify seller; if Yes → generate Invoice → *Buyer* pays → *Gateway (`Payment success?`)*: if No → retry; if Yes → hold in Escrow (`PaidInEscrow`) → Seller ships (`Shipped`) → Buyer confirms delivery → release funds (`Completed`).

---

## 6. End-to-End Traceability Matrix

| Use Case | Functional Req(s) | Bounded Context / Service | Primary API / Hub / Worker | Frontend Screen |
| :--- | :--- | :--- | :--- | :--- |
| UC-01, UC-02 | FR-1, FR-1-1 | `Identity` (`CoreApi`) | `POST /api/v1/auth/register`, `POST /api/v1/auth/login`, `POST /api/v1/auth/logout` | Login / Register (`/login`, `/register`) |
| UC-03 | FR-1-2 | `Identity` (`CoreApi`) | `GET/PUT /api/v1/profile`, `POST /api/v1/profile/wallet/deposit`, `GET /api/v1/profile/wallet/transactions` | Profile Dashboard (`/profile`) |
| UC-04, UC-05, UC-06, UC-07 | FR-2, FR-2-1..FR-2-4 | `Catalog` (`CoreApi`) | `POST /api/v1/lots`, `POST /api/v1/lots/{id}/images`, `GET /api/v1/categories` | Create Lot (`/lots/create`) |
| — | FR-2-5..FR-2-7 | `Catalog` (`CoreApi`) | `GET /api/v1/lots` (search, filter, sort, paginate) | Catalog (`/catalog`) |
| UC-12 | FR-3-7 | `Catalog` (`CoreApi`) | `GET /api/v1/lots/hot` | Home (`/`) |
| UC-08, UC-09, UC-10, UC-11 | FR-3, FR-3-1..FR-3-6 | `Bidding` (`CoreApi`) | `POST /api/v1/lots/{id}/bids`, `POST /api/v1/lots/{id}/proxy-bids`, `POST /api/v1/lots/{id}/buy-now`, `GET /api/v1/lots/{id}/bids` | Lot Details (`/lots/:id`) |
| UC-16 | FR-3-5, FR-4-4 | `NotificationService` (SignalR) | `/hubs/auction` (`BidPlaced`, `OutbidNotification`, `AuctionExtended`, `AuctionEnded`) | Home, Catalog, Lot Details, Header Toasts |
| UC-13, UC-14 | FR-4-1..FR-4-4 | `AuctionWorker` + `Billing` | Background timer scan → internal close + `Billing` invoice creation | Lot Details, Invoices (`/profile/invoices`) |
| UC-15, UC-17 | FR-4-5 | `Billing` (`CoreApi`) + Gateway | `POST /api/v1/invoices/{id}/pay`, `POST /api/v1/webhooks/payments` | Payment Checkout (`/invoices/:id/pay`) |
| UC-18 | FR-4-6, FR-4-7 | `Billing` (`CoreApi`) | `POST /api/v1/invoices/{id}/ship`, `POST /api/v1/invoices/{id}/confirm-delivery` | Profile Dashboard / Invoices |
