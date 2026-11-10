# 07 — Angular Frontend Specification

> **Source of Truth:** Derived from `wireframes/*.html`, `тз.docx` (§4.1.1), and user requirements (Tailwind CSS + bilingual EN/UK switcher).

---

## 1. Tech Stack & UI Architecture

- **Framework:** Angular (Standalone Components, Signals, Reactive Forms, Functional Route Guards & HTTP Interceptors).
- **Styling:** Tailwind CSS (responsive mobile-first layout supporting `320px` to `1280px+`).
- **Bilingual i18n (`en` / `uk`):**
  - Header contains a prominent **EN | UK** language toggle button.
  - `I18nService` holds a `Signal<'en' | 'uk'>`, loads `assets/i18n/en.json` and `assets/i18n/uk.json`, persists choice in `localStorage`, and exposes `t(key, params?)` / `translate` pipe.
  - Zero hardcoded UI strings in templates.
- **Real-Time Client (`AuctionSignalRService`):**
  - Connects to `/hubs/auction` with JWT `accessTokenFactory`.
  - Automatically joins/leaves `lot:{lotId}` on `LotDetailsComponent` init/destroy.
  - On reconnect, re-fetches `GET /api/v1/lots/{id}` to resync state.
  - Displays toast notifications when `OutbidNotification` or `InvoiceCreated` arrives.
- **Server-Synced Countdown Timer:**
  - Computes `clockOffsetMs = Date.parse(serverTimeUtc) - Date.now()` from API responses so client clock skew never causes inaccurate timers.

---

## 2. Routes & Screens (8 Wireframe Pages)

| # | Route | Screen | Auth Guard | Wireframe Mapping |
| :--- | :--- | :--- | :--- | :--- |
| 1 | `/` | **Home Page** | Public | `wireframes/index.html` |
| 2 | `/login`, `/register` | **Login & Register** | Guest / Public | `wireframes/login.html` |
| 3 | `/catalog` | **Lot Catalog** | Public | `wireframes/catalog.html` |
| 4 | `/lots/create` | **Create New Lot** | `authGuard` | `wireframes/create-lot.html` |
| 5 | `/lots/:id` | **Lot Details & Bidding** | Public (Bid actions require Auth) | `wireframes/lot-details.html` |
| 6 | `/profile` | **User Dashboard** | `authGuard` | `wireframes/profile.html` |
| 7 | `/profile/invoices` | **Won Lots & Invoices** | `authGuard` | `wireframes/invoices.html` |
| 8 | `/invoices/:id/pay` | **Payment Checkout** | `authGuard` | `wireframes/payment.html` |

---

## 3. Screen-by-Screen Functional Requirements

### 3.1 Global Header & Navigation
- Brand Logo (`AuctionHub` / `Аукціон`) linking to `/`.
- Navigation links: **Home**, **Catalog**, **Create Lot** (when logged in), **Profile** (when logged in).
- **EN / UK** language toggle button.
- Auth controls: **Login** + **Register** when logged out; **User Name + Available Balance + Logout** when logged in.

### 3.2 Home (`/`)
- Hero banner ("Welcome to the Auction Platform" + primary CTA to Catalog / Create Lot).
- **Hot Lots Right Now** grid (top 4 active lots from `GET /api/v1/lots/hot`): image thumbnail, title, current price, live countdown timer, bid count, and **Place Bid** button linking to `/lots/:id`.

### 3.3 Login & Register (`/login`, `/register`)
- Centered card layout.
- Login: Email, Password, **Sign In** button, link to Register.
- Register: Full Name, Email, Phone (optional), Password (with complexity hint), Confirm Password, **Create Account** button, link to Login.

### 3.4 Catalog (`/catalog`)
- Left Filter Sidebar: Search input (debounced), Category dropdown (`nameEn` / `nameUk` based on active language), Min/Max Price inputs, Status checkboxes (`Active`, `Scheduled`/`Upcoming`, `Ended`), Clear Filters button.
- Main Area: Sort dropdown (`Popularity`, `Ending Soon`, `Price: Low to High`, `Price: High to Low`, `Newest`), responsive grid of lot cards, and pagination bar.

### 3.5 Lot Details & Bidding (`/lots/:id`)
- Two-column layout:
  - **Left Column:** Image gallery (primary image + thumbnails, placeholder if none), Lot Title, Category & Condition badges, Detailed Description, JSONB Item Attributes table.
  - **Right Column (Bidding Panel):**
    - Current Price highlight + Bid Count.
    - Live Countdown Timer + **(Soft Close Enabled)** badge when `softCloseEnabled === true`.
    - **Manual Bid Form:** Numeric input pre-filled with `minNextBid`, **Place Bid** button. On `409 Conflict`, automatically refreshes lot state and shows localized "Price updated, please review and bid again" banner.
    - **Buy Now Button** (shown if `buyNowPrice` is set and `currentPrice < buyNowPrice`).
    - **Set Auto-Bid (Proxy Bid) Panel:** Max limit input + **Set Auto-Bid** button.
    - **Recent Bids Table:** Masked Bidder (`user_***a4f`), Amount, Auto-Bid badge, Timestamp.

### 3.6 Create New Lot (`/lots/create`)
- Single-column form:
  - Basic Info: Title, Description, Category, Condition, optional custom attributes.
  - Price Settings: Starting Price, Bid Step, Optional Reserve Price, Optional Buy-Now Price.
  - Time Settings: Duration presets (`1h`, `3h`, `6h`, `12h`, `1d`, `3d`, `7d`, `14d`) OR custom `EndsAt` datetime picker, Soft Close toggle (default `true`).
  - Media Upload: Drag & Drop zone accepting `.jpg/.jpeg/.png/.webp` (≤ 5 MB each) with preview thumbnails.
  - **Publish Lot** & **Cancel** buttons.

### 3.7 Profile Dashboard (`/profile`)
- Sidebar menu: **My Profile**, **Active Bids**, **My Lots**, **Invoices** (`/profile/invoices`).
- Main Area:
  - **My Profile Card:** Full Name, Email, Phone, **Edit Profile**, **Change Password**.
  - **Account Balance Card:** Available Balance, Held Balance, **Add Funds** quick-deposit modal, **Transaction History** drawer/table.
  - **Active Bids Table:** Lot Title, My Bid / Proxy Max, Current Price, Status badge (`Winning` / `Outbid`), **Continue Bidding** link.
  - **My Lots Table:** Seller's lots with status, current price, **Create New Lot** CTA, and **Ship Item** modal trigger (for `PaidInEscrow` sold lots).

### 3.8 Won Lots & Invoices (`/profile/invoices`)
- Table listing won/sold invoices: Invoice Number, Lot Title, Final Bid, Platform Fee, Total Amount, Status (`Unpaid`, `PaidInEscrow`, `Shipped`, `Completed`).
- Actions:
  - Buyer + `Unpaid`: **Pay Now** → `/invoices/:id/pay`.
  - Buyer + `Shipped`: **Confirm Delivery** (releases escrow funds).
  - Seller + `PaidInEscrow`: **Enter Shipping Info** modal.

### 3.9 Payment Checkout (`/invoices/:id/pay`)
- Centered checkout form:
  - **Order Summary:** Lot Title, Final Bid Amount, Platform Fee (5%), Total to Pay.
  - **Payment Details:** Cardholder Name, Email, Card Number, Expiry (`MM/YY`), CVV.
  - **Confirm Payment** & **Cancel** buttons.
