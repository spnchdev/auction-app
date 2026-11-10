# 08 — Testing & Verification Specification

> **Source of Truth:** Derived from `тз.docx` (§7) and `записка.docx` (§4).

---

## 1. Test Pyramid & Coverage Targets

### 1.1 Unit Tests (`AuctionPlatform.UnitTests`)
- **Soft Close:**
  - Bid placed when `EndsAt - Now = 4m 59s` (`SoftCloseEnabled = true`) → `EndsAt` shifts to `Now + 5m`.
  - Bid placed when `EndsAt - Now = 5m 01s` → `EndsAt` unchanged.
  - Bid placed when `SoftCloseEnabled = false` and `1m` remaining → `EndsAt` unchanged.
- **Proxy Bidding:**
  - First proxy bid sets price to `StartPrice` (not `MaxAmount`).
  - Manual bid vs higher proxy triggers auto counter-bid at `min(M_L, B + Step)`.
  - Proxy vs proxy: higher max wins at `min(M_winner, M_loser + Step)`.
  - Exact tie (`M_U == M_L`): earlier `CreatedAt` retains lead at `M_L`.
  - Leader raising own `MaxAmount` does **not** raise `CurrentPrice` and only holds delta.
  - Outbid user's `HeldBalance` is released back to `Balance`.
- **Hot Lots Popularity Score:**
  - Verify monotonic increase with more bids/views and shorter remaining time; verify `ε = 0.05h` floor prevents division by zero.
- **Validators:**
  - Password complexity, image magic bytes & 5 MB limit, `BuyNowPrice > StartPrice`, `EndsAt > StartsAt`.

### 1.2 Integration Tests (`AuctionPlatform.IntegrationTests`, xUnit + PostgreSQL)
- **Optimistic Concurrency Race Test:**
  - Fire `N = 20` concurrent `POST /api/v1/lots/{id}/bids` requests with the same amount against a real PostgreSQL instance.
  - Assert **exactly 1** succeeds (`200 OK`), remaining fail with `409 Conflict` (`CONCURRENCY_CONFLICT`) or `400 Bad Request` (`BID_TOO_LOW`), `lot.BidsCount` increments by 1, and wallet `Balance + HeldBalance` sums remain exact.
- **Full Auth → Catalog → Bidding → Settlement Flow:**
  - Register Seller + Buyer, deposit funds, create lot, place bids, run `AuctionWorker` close logic, verify `Invoice` creation, submit payment, verify webhook marks `PaidInEscrow`, ship & confirm delivery → `Completed` and Seller wallet credited.

### 1.3 Frontend Verification
- `npx ng build --configuration production` completes with zero errors.
- Language switcher toggles all UI labels between `EN` and `UK`.

---

## 2. End-to-End Control Example (Coursework Defense Scenario)

This deterministic scenario verifies every Use Case (`UC-01`–`UC-18`) end-to-end:
1. **Registration & Funding:** Register `seller@test.local`, `buyer1@test.local`, and `buyer2@test.local` (`UC-01`, `UC-02`); both buyers deposit `$1,000` (`UC-03`).
2. **Lot Creation:** Seller creates *"Vintage Mechanical Watch"* with `StartPrice = $100`, `BidStep = $10`, `BuyNowPrice = $500`, `SoftCloseEnabled = true`, duration `6 minutes`, and uploads a valid `.jpg` (`UC-04`–`UC-07`).
3. **Proxy & Manual Bidding + Soft Close:**
   - `buyer1` sets Proxy Bid `Max = $200` (`UC-11`) → price becomes `$100`, leader `buyer1`, `$200` held.
   - `buyer2` places Manual Bid `$120` (`UC-08`, `UC-09`) → `buyer1` auto-bids `$130`, `buyer2` receives `OutbidNotification` (`UC-16`).
   - Wait until `< 5 minutes` remain, `buyer2` places Manual Bid `$220` → `buyer2` takes lead at `$220`, `buyer1`'s `$200` hold is released, and **Soft Close (`UC-10`)** extends `EndsAt` by `+5 minutes` via SignalR.
4. **Settlement & Escrow:**
   - Auction closes via `AuctionWorker` (`UC-13`) → `Sold` to `buyer2` at `$220`, **Invoice** generated for `$220 + $11 (5% fee) = $231` (`UC-14`).
   - `buyer2` pays on `/invoices/:id/pay` (`UC-15`, `UC-17`) → status `PaidInEscrow`.
   - Seller enters tracking number (`UC-18`) → `Shipped`.
   - `buyer2` clicks **Confirm Delivery** → status `Completed`, Seller wallet credited `$220`.
