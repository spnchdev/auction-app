# 04 — PostgreSQL Database Schema Specification

> **Database Engine:** PostgreSQL 16 (compatible with PostgreSQL 14+, MVCC + ACID).  
> **Schema Isolation:** Separate logical schemas per Bounded Context: `identity`, `catalog`, `bidding`, `billing`.

---

## 1. Entity-Relationship Diagram

```mermaid
erDiagram
    USERS ||--o{ WALLET_TRANSACTIONS : has
    USERS ||--o{ LOTS : sells
    CATEGORIES ||--o{ LOTS : categorizes
    LOTS ||--o{ LOT_IMAGES : contains
    LOTS ||--o{ BIDS : receives
    USERS ||--o{ BIDS : places
    LOTS ||--o{ PROXY_BIDS : has
    USERS ||--o{ PROXY_BIDS : configures
    LOTS ||--o| INVOICES : settles_to
    USERS ||--o{ INVOICES : billed_to
    INVOICES ||--o{ PAYMENT_TRANSACTIONS : paid_via
    INVOICES ||--o| SHIPMENTS : fulfilled_by

    USERS {
        uuid id PK
        varchar email UK
        varchar password_hash
        varchar full_name
        varchar phone
        numeric balance
        numeric held_balance
        timestamptz created_at
        timestamptz updated_at
    }

    WALLET_TRANSACTIONS {
        uuid id PK
        uuid user_id FK
        uuid lot_id
        varchar type
        numeric amount
        varchar description
        timestamptz created_at
    }

    CATEGORIES {
        uuid id PK
        varchar slug UK
        varchar name_en
        varchar name_uk
    }

    LOTS {
        uuid id PK
        uuid seller_id FK
        uuid category_id FK
        uuid current_winner_id
        varchar title
        text description
        varchar item_condition
        jsonb attributes
        numeric start_price
        numeric bid_step
        numeric current_price
        numeric reserve_price
        numeric buy_now_price
        varchar status
        boolean soft_close_enabled
        int bids_count
        int views_count
        double popularity_score
        timestamptz starts_at
        timestamptz ends_at
        timestamptz created_at
        uint xmin
    }

    LOT_IMAGES {
        uuid id PK
        uuid lot_id FK
        varchar file_name
        varchar url
        varchar content_type
        bigint size_bytes
        int sort_order
        timestamptz created_at
    }

    BIDS {
        uuid id PK
        uuid lot_id FK
        uuid bidder_id FK
        numeric amount
        boolean is_auto_bid
        timestamptz created_at
    }

    PROXY_BIDS {
        uuid id PK
        uuid lot_id FK
        uuid bidder_id FK
        numeric max_amount
        numeric held_amount
        boolean is_active
        timestamptz created_at
        timestamptz updated_at
    }

    INVOICES {
        uuid id PK
        varchar invoice_number UK
        uuid lot_id FK
        uuid buyer_id FK
        uuid seller_id FK
        numeric final_bid_amount
        numeric platform_fee
        numeric total_amount
        varchar status
        timestamptz created_at
        timestamptz paid_at
        timestamptz completed_at
    }

    PAYMENT_TRANSACTIONS {
        uuid id PK
        uuid invoice_id FK
        varchar gateway_token
        varchar external_transaction_id
        numeric amount
        varchar status
        varchar failure_reason
        timestamptz created_at
    }

    SHIPMENTS {
        uuid id PK
        uuid invoice_id FK
        varchar carrier
        varchar tracking_number
        varchar shipping_instructions
        timestamptz shipped_at
        timestamptz delivered_at
    }
```

---

## 2. Schema `identity`

### `identity.users`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | User identifier |
| `email` | `varchar(255)` | `NOT NULL, UNIQUE` | Lowercased email |
| `password_hash` | `varchar(512)` | `NOT NULL` | Salted cryptographic hash |
| `full_name` | `varchar(150)` | `NOT NULL` | Display name |
| `phone` | `varchar(30)` | `NULL` | Contact phone |
| `balance` | `numeric(18,2)` | `NOT NULL, DEFAULT 0, CHECK (balance >= 0)` | Available virtual funds |
| `held_balance` | `numeric(18,2)` | `NOT NULL, DEFAULT 0, CHECK (held_balance >= 0)` | Funds locked on active bids/proxies |
| `created_at` | `timestamptz` | `NOT NULL` | UTC creation time |
| `updated_at` | `timestamptz` | `NOT NULL` | UTC last update time |

### `identity.wallet_transactions`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | Transaction ID |
| `user_id` | `uuid` | `NOT NULL, FK -> identity.users(id)` | Account owner |
| `lot_id` | `uuid` | `NULL` | Related lot (for Hold/Release) |
| `type` | `varchar(30)` | `NOT NULL` | `Deposit`, `Hold`, `Release`, `EscrowPayout`, `SettlementDebit` |
| `amount` | `numeric(18,2)` | `NOT NULL, CHECK (amount > 0)` | Positive amount |
| `description` | `varchar(500)` | `NOT NULL` | Audit description |
| `created_at` | `timestamptz` | `NOT NULL` | UTC timestamp |

---

## 3. Schema `catalog`

### `catalog.categories`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | Category ID |
| `slug` | `varchar(64)` | `NOT NULL, UNIQUE` | e.g., `electronics`, `collectibles`, `jewelry`, `books`, `art`, `sports`, `fashion` |
| `name_en` | `varchar(100)` | `NOT NULL` | English label |
| `name_uk` | `varchar(100)` | `NOT NULL` | Ukrainian label |

### `catalog.lots`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | Lot ID |
| `seller_id` | `uuid` | `NOT NULL` | Logical FK to `identity.users(id)` |
| `category_id` | `uuid` | `NOT NULL, FK -> catalog.categories(id)` | Category |
| `current_winner_id` | `uuid` | `NULL` | Current highest bidder |
| `title` | `varchar(200)` | `NOT NULL` | Lot title |
| `description` | `text` | `NOT NULL` | Detailed description |
| `item_condition` | `varchar(30)` | `NOT NULL` | `New`, `LikeNew`, `Used`, `Vintage`, `ForParts` |
| `attributes` | `jsonb` | `NOT NULL, DEFAULT '{}'::jsonb` | Category-specific metadata (e.g., brand, year) |
| `start_price` | `numeric(18,2)` | `NOT NULL, CHECK (start_price > 0)` | Initial price |
| `bid_step` | `numeric(18,2)` | `NOT NULL, CHECK (bid_step > 0)` | Minimum increment |
| `current_price` | `numeric(18,2)` | `NOT NULL` | Current highest bid (initially `start_price`) |
| `reserve_price` | `numeric(18,2)` | `NULL` | Optional hidden minimum sale price |
| `buy_now_price` | `numeric(18,2)` | `NULL` | Optional instant-buy price (`> start_price`) |
| `status` | `varchar(20)` | `NOT NULL` | `Scheduled`, `Active`, `Ended`, `Sold`, `Unsold`, `Cancelled` |
| `soft_close_enabled` | `boolean` | `NOT NULL, DEFAULT true` | Enables +5 min Soft Close |
| `bids_count` | `integer` | `NOT NULL, DEFAULT 0` | Total accepted bids |
| `views_count` | `integer` | `NOT NULL, DEFAULT 0` | Lot detail views |
| `popularity_score` | `double precision` | `NOT NULL, DEFAULT 0` | Cached Hot Lots score `S` |
| `starts_at` | `timestamptz` | `NOT NULL` | Auction start UTC |
| `ends_at` | `timestamptz` | `NOT NULL` | Auction end UTC (mutable by Soft Close) |
| `created_at` | `timestamptz` | `NOT NULL` | Creation UTC |
| `xmin` | `xid` (EF `uint`) | PostgreSQL system column | Optimistic concurrency token |

### `catalog.lot_images`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | Image ID |
| `lot_id` | `uuid` | `NOT NULL, FK -> catalog.lots(id) ON DELETE CASCADE` | Parent lot |
| `file_name` | `varchar(255)` | `NOT NULL` | Sanitized UUID filename |
| `url` | `varchar(500)` | `NOT NULL` | Public relative URL `/uploads/lots/{lotId}/{fileName}` |
| `content_type` | `varchar(50)` | `NOT NULL` | `image/jpeg`, `image/png`, `image/webp` |
| `size_bytes` | `bigint` | `NOT NULL, CHECK (size_bytes <= 5242880)` | Max 5 MB |
| `sort_order` | `integer` | `NOT NULL, DEFAULT 0` | Display order |
| `created_at` | `timestamptz` | `NOT NULL` | Upload UTC |

---

## 4. Schema `bidding`

### `bidding.bids`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | Bid ID |
| `lot_id` | `uuid` | `NOT NULL` | Logical FK to `catalog.lots(id)` |
| `bidder_id` | `uuid` | `NOT NULL` | Logical FK to `identity.users(id)` |
| `amount` | `numeric(18,2)` | `NOT NULL, CHECK (amount > 0)` | Bid amount |
| `is_auto_bid` | `boolean` | `NOT NULL, DEFAULT false` | True if placed by Proxy Bidding engine |
| `created_at` | `timestamptz` | `NOT NULL` | UTC timestamp |

### `bidding.proxy_bids`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | Proxy Bid ID |
| `lot_id` | `uuid` | `NOT NULL` | Target lot |
| `bidder_id` | `uuid` | `NOT NULL` | Buyer |
| `max_amount` | `numeric(18,2)` | `NOT NULL, CHECK (max_amount > 0)` | Maximum auto-bid limit |
| `held_amount` | `numeric(18,2)` | `NOT NULL, DEFAULT 0` | Currently held wallet amount for this proxy |
| `is_active` | `boolean` | `NOT NULL, DEFAULT true` | Active until outbid or lot closes |
| `created_at` | `timestamptz` | `NOT NULL` | Used for tie-breaking (earlier wins) |
| `updated_at` | `timestamptz` | `NOT NULL` | Last limit update |

*Unique Index:* `UNIQUE (lot_id, bidder_id) WHERE is_active = true`

---

## 5. Schema `billing`

### `billing.invoices`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | Invoice ID |
| `invoice_number` | `varchar(32)` | `NOT NULL, UNIQUE` | Human-readable e.g. `INV-2026-00001` |
| `lot_id` | `uuid` | `NOT NULL, UNIQUE` | One invoice per sold lot |
| `buyer_id` | `uuid` | `NOT NULL` | Winning buyer |
| `seller_id` | `uuid` | `NOT NULL` | Lot seller |
| `final_bid_amount` | `numeric(18,2)` | `NOT NULL` | Winning price |
| `platform_fee` | `numeric(18,2)` | `NOT NULL` | 5% buyer fee |
| `total_amount` | `numeric(18,2)` | `NOT NULL` | `final_bid_amount + platform_fee` |
| `status` | `varchar(20)` | `NOT NULL` | `Unpaid`, `PaidInEscrow`, `Shipped`, `Completed`, `Cancelled` |
| `created_at` | `timestamptz` | `NOT NULL` | Creation UTC |
| `paid_at` | `timestamptz` | `NULL` | Payment webhook confirmation UTC |
| `completed_at` | `timestamptz` | `NULL` | Delivery confirmation / escrow release UTC |

### `billing.payment_transactions`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | Transaction ID |
| `invoice_id` | `uuid` | `NOT NULL, FK -> billing.invoices(id)` | Target invoice |
| `gateway_token` | `varchar(128)` | `NOT NULL` | Tokenized card reference (no raw PAN/CVV) |
| `external_transaction_id` | `varchar(128)` | `NULL` | Gateway reference |
| `amount` | `numeric(18,2)` | `NOT NULL` | Charged amount |
| `status` | `varchar(20)` | `NOT NULL` | `Pending`, `Succeeded`, `Failed` |
| `failure_reason` | `varchar(255)` | `NULL` | Error detail if failed |
| `created_at` | `timestamptz` | `NOT NULL` | UTC timestamp |

### `billing.shipments`
| Column | PostgreSQL Type | Constraints | Notes |
| :--- | :--- | :--- | :--- |
| `id` | `uuid` | `PRIMARY KEY` | Shipment ID |
| `invoice_id` | `uuid` | `NOT NULL, UNIQUE, FK -> billing.invoices(id)` | Parent invoice |
| `carrier` | `varchar(100)` | `NOT NULL` | e.g., `Nova Poshta`, `DHL` |
| `tracking_number` | `varchar(100)` | `NOT NULL` | Waybill / tracking code |
| `shipping_instructions` | `varchar(500)` | `NOT NULL` | System-generated instructions for seller |
| `shipped_at` | `timestamptz` | `NOT NULL` | Seller dispatch UTC |
| `delivered_at` | `timestamptz` | `NULL` | Buyer confirmation UTC |

---

## 6. Key Performance Indexes

1. **Full-Text Search (`catalog.lots`):**
   ```sql
   CREATE INDEX ix_lots_fts ON catalog.lots
   USING GIN (to_tsvector('simple', title || ' ' || description));
   ```
2. **Catalog Filtering & Worker Polling (`catalog.lots`):**
   - `ix_lots_status_ends_at` on `(status, ends_at)` — used by `AuctionWorker` every 5s and catalog active/upcoming queries.
   - `ix_lots_category_status_price` on `(category_id, status, current_price)` — fast catalog filtering.
   - `ix_lots_popularity` on `(status, popularity_score DESC)` — fast Hot Lots retrieval.
3. **Bidding History (`bidding.bids`):**
   - `ix_bids_lot_created_at` on `(lot_id, created_at DESC)` — Recent Bids table.
   - `ix_bids_bidder_lot` on `(bidder_id, lot_id)` — Profile Active Bids.
4. **JSONB Attributes (`catalog.lots`):**
   - `ix_lots_attributes_gin` using `GIN (attributes)`.
