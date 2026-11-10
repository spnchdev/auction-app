# 03 — Domain Algorithms & State Machines

> **Source of Truth:** Derived from `записка.docx` (§1.2.2, §1.3, §2.1, §3.3.1), `bpmn/file1..3.bpmn`, and `тз.docx`.

---

## 1. Lot Lifecycle State Machine

```mermaid
stateDiagram-v2
    [*] --> Scheduled : Seller publishes with future StartsAt
    [*] --> Active : Seller publishes with StartsAt <= Now
    Scheduled --> Active : AuctionWorker activates at StartsAt
    Active --> Active : Valid Bid / Soft Close (+5 min)
    Active --> Sold : Buy-Now executed
    Active --> Ended : EndsAt <= Now (AuctionWorker)
    Ended --> Sold : BidsCount > 0 and CurrentPrice >= ReservePrice
    Ended --> Unsold : BidsCount == 0 or CurrentPrice < ReservePrice
    Scheduled --> Cancelled : Seller cancels before start
```

**Invariants:**
- Bids and Proxy Bids are accepted **only** when `Status == Active` and `EndsAt > UtcNow`.
- A Seller **cannot** cancel a lot once `Status == Active` and `BidsCount > 0`.
- A Seller **cannot** bid on or Buy-Now their own lot (`buyerId == lot.SellerId` → `400 Bad Request`).

---

## 2. Soft Close Algorithm (Anti-Sniping)

**Purpose:** Prevent last-millisecond sniping bots from winning without giving human participants time to react (`UC-10`, `FR-3-4`).

**Parameters (per lot, with defaults):**
- `SoftCloseEnabled`: `bool` (default `true`)
- `SoftCloseThreshold`: `TimeSpan` = `5 minutes` ($t_{\text{threshold}}$)
- `SoftCloseExtension`: `TimeSpan` = `5 minutes` ($t_{\text{extension}}$)

**Formula:**
Let $T_{\text{now}}$ be the server UTC timestamp when a valid bid is committed, and $T_{\text{end}}$ be the lot's current `EndsAt`.
$$\Delta t = T_{\text{end}} - T_{\text{now}}$$
If `SoftCloseEnabled == true` AND $0 < \Delta t < t_{\text{threshold}}$:
$$T_{\text{new\_end}} = T_{\text{now}} + t_{\text{extension}}$$

**Behavior:**
- Executed atomically in the same transaction as the bid update.
- If extended, `AuctionExtendedEvent` (or `Extended = true` + `NewEndsAt` in `BidPlacedEvent`) is published to RabbitMQ so all SignalR clients immediately update their countdown timer.

---

## 3. Proxy Bidding (Auto-Bid) Algorithm

**Purpose:** Allow buyers to set a maximum willingness-to-pay (`MaxAmount`) while the system automatically bids the minimum increment needed to stay in the lead (`UC-11`, `FR-3-6`).

Let:
- $P$ = `lot.CurrentPrice`
- $P_0$ = `lot.StartPrice`
- $S$ = `lot.BidStep` ($S > 0$)
- $L$ = `lot.CurrentWinnerId` (nullable)
- `MinNextBid` = $(L == \text{null}) ? P_0 : P + S$

### Case A — Manual Bid $B$ by Buyer $U$
1. Reject if $B < \text{MinNextBid}$ (`BID_TOO_LOW`).
2. Reject if $U == L$ (`ALREADY_HIGHEST_BIDDER` — prevent self-outbidding on manual bids).
3. Check if an active competing `ProxyBid` exists for $L$ with limit $M_L$:
   - **No competing proxy:**
     - `lot.CurrentPrice = B`, `lot.CurrentWinnerId = U`, record manual `Bid(U, B)`.
   - **Competing proxy exists with $M_L \ge B + S$:**
     - Record manual `Bid(U, B)` (transient challenger).
     - System generates automatic counter-bid for $L$: `newPrice = min(M_L, B + S)`.
     - `lot.CurrentPrice = newPrice`, `lot.CurrentWinnerId = L`, record auto `Bid(L, newPrice, IsAutoBid = true)`.
     - Notify $U$ that they were immediately outbid (`OutbidNotification`).
   - **Competing proxy exists with $M_L < B + S$:**
     - If $B > M_L$: `lot.CurrentPrice = B`, `lot.CurrentWinnerId = U`, record manual `Bid(U, B)`.
     - Notify $L$ that their proxy limit was exceeded (`OutbidNotification`).

### Case B — Setting/Updating Proxy Bid $M_U$ by Buyer $U$
1. Verify $M_U \ge \text{MinNextBid}$ (or if $U == L$, verify $M_U > P$ and $M_U > \text{existing } M_U$).
2. **If $U == L$ (current leader raising their own max limit):**
   - Simply update $U$'s `ProxyBid.MaxAmount = M_U` and adjust wallet hold by `M_U - oldHold`. **Do NOT** increase `CurrentPrice`!
3. **If $L == \text{null}$ (first bid on lot):**
   - Save `ProxyBid(U, M_U)`.
   - `lot.CurrentPrice = P_0`, `lot.CurrentWinnerId = U`, record auto `Bid(U, P_0, IsAutoBid = true)`.
4. **If $L \neq \text{null}$ and $U \neq L$:**
   - **Subcase 4a: $L$ has no proxy bid (only manual bid at $P$):**
     - Save `ProxyBid(U, M_U)`.
     - `newPrice = min(M_U, P + S)`.
     - `lot.CurrentPrice = newPrice`, `lot.CurrentWinnerId = U`, record auto `Bid(U, newPrice, IsAutoBid = true)`.
     - Notify $L$ of outbid.
   - **Subcase 4b: $L$ has active proxy bid $(M_L, T_L)$:**
     - **If $M_U > M_L$:**
       - $U$ wins: `newPrice = min(M_U, M_L + S)`.
       - `lot.CurrentPrice = newPrice`, `lot.CurrentWinnerId = U`.
       - Record auto-bid for $L$ at $M_L$ (audit trail) and auto-bid for $U$ at `newPrice`.
       - Deactivate $L$'s proxy (`IsActive = false`), release $L$'s wallet hold, notify $L$ of outbid.
     - **If $M_U < M_L$:**
       - $L$ retains lead: `newPrice = min(M_L, M_U + S)`.
       - `lot.CurrentPrice = newPrice`, `lot.CurrentWinnerId = L`.
       - Record auto-bid for $U$ at $M_U$ and auto-bid for $L$ at `newPrice`.
       - Mark $U$'s proxy `IsActive = false`, release $U$'s hold, notify $U$ of outbid.
     - **If $M_U == M_L$ (Exact Tie-Breaker):**
       - Earlier proxy timestamp ($T_L < T_U$) wins!
       - `lot.CurrentPrice = M_L`, `lot.CurrentWinnerId = L`.
       - Record auto-bid for $L$ at $M_L$; $U$'s proxy is marked `IsActive = false` and $U$ is notified of outbid.

### Worked Numerical Trace (Start = `$100`, Step = `$10`)
1. **Alice** sets Proxy `Max = $200` → Lot has no bids → `CurrentPrice = $100`, Winner = **Alice** (`$100`).
2. **Bob** places Manual Bid `$120` → Alice's proxy `$200 >= $120 + $10` → System auto-bids `$130` for **Alice** → `CurrentPrice = $130`, Winner = **Alice**.
3. **Charlie** sets Proxy `Max = $250` → `250 > 200` → `newPrice = min(250, 200 + 10) = $210` → `CurrentPrice = $210`, Winner = **Charlie**.

---

## 4. Virtual Wallet Hold & Balance Invariant

To guarantee a bidder has funds without charging cards on every bid (`FR-3-2`):
- Each user has `Balance` (available funds) and `HeldBalance` (locked for active winning bids / active proxy limits).
- **Available Funds** = `Balance` (when placing a bid of amount $A$, `HeldBalance` increases by $A$ and `Balance` decreases by $A$).
- When a user raises their own bid/proxy on the same lot, only the **delta** (`newHold - previousHoldForThisLot`) is locked.
- When a user is **outbid**, their previous hold for that lot is **immediately released** (`HeldBalance -= prevHold`, `Balance += prevHold`) inside the same DB transaction.

---

## 5. Optimistic Concurrency Control (`xmin`)

- `catalog.lots` maps PostgreSQL's `xmin` system column as an EF Core concurrency token (`builder.Property<uint>("xmin").IsRowVersion()`).
- Every bid/proxy/buy-now/close operation runs inside a `BeginTransactionAsync()` block.
- If two concurrent requests read the same `xmin` and try to update `catalog.lots`:
  - The first request commits and increments `xmin`.
  - The second request throws `DbUpdateConcurrencyException`, rolls back cleanly, and returns **HTTP `409 Conflict`** with `ProblemDetails` containing `code: "CONCURRENCY_CONFLICT"` and `currentPrice` so the client can immediately retry or sync.

---

## 6. Hot Lots Popularity Ranking Formula

Used by `GET /api/v1/lots/hot` (`UC-12`, `FR-3-7`, `записка.docx` eq. 1.1 & 3.2):

$$S = \frac{W_1 \cdot B + W_2 \cdot V}{\max(T_{\text{end}} - T_{\text{now}}, \varepsilon)^\alpha}$$

Where:
- $B$ = `lot.BidsCount` (total bids on lot)
- $V$ = `lot.ViewsCount` (unique/tracked lot views)
- $T_{\text{end}} - T_{\text{now}}$ = remaining time in **hours**
- **Configured Constants:**
  - $W_1 = 5.0$ (bids weighted 5× higher than views)
  - $W_2 = 1.0$
  - $\alpha = 1.5$ (urgency exponent)
  - $\varepsilon = 0.05\text{ hours}$ (`3 minutes` floor to prevent division by zero near expiry)
- Only `Active` lots are included in `Hot Lots`.

---

## 7. Buy-Now & Auction Settlement + Escrow

- **Buy-Now (`POST /api/v1/lots/{id}/buy-now`):**
  - Allowed only if `lot.Status == Active` and `lot.BuyNowPrice != null` and `lot.CurrentPrice < lot.BuyNowPrice`.
  - Atomically sets `CurrentPrice = BuyNowPrice`, `CurrentWinnerId = buyerId`, `Status = Sold`, `EndedAt = UtcNow`, releases any prior leader's hold, and creates an `Invoice`.
- **Timer Settlement (`AuctionWorker`):**
  - Polls every `5 seconds` for lots where `Status == Active` and `EndsAt <= UtcNow`.
  - Locks/updates each expired lot with `xmin`:
    - If `BidsCount == 0` OR (`ReservePrice != null && CurrentPrice < ReservePrice`): sets `Status = Unsold`, releases any hold if reserve unmet, publishes `AuctionEndedEvent(Sold = false)`.
    - Else: sets `Status = Sold`, creates `Invoice` (`PlatformFee = round(FinalBid * 0.05, 2)`, `TotalAmount = FinalBid + PlatformFee`), publishes `AuctionEndedEvent(Sold = true)` + `InvoiceCreatedEvent`.
- **Escrow Lifecycle (`Billing`):**
  1. `Unpaid` → Buyer submits checkout → Gateway returns token & fires webhook → `PaidInEscrow` (funds held in platform escrow).
  2. `PaidInEscrow` → Seller submits shipping tracking/confirmation (`POST /invoices/{id}/ship`) → `Shipped`.
  3. `Shipped` → Buyer confirms delivery (`POST /invoices/{id}/confirm-delivery`) → `Completed` (releases `FinalBid` to Seller's wallet `Balance`).
