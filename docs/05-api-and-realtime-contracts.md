# 05 — REST API, SignalR & RabbitMQ Contracts

> **Base Path:** `/api/v1` (hosted by `CoreApi` on port `5000`).  
> **Real-Time Hub:** `/hubs/auction` (hosted by `NotificationService` on port `5001`).  
> **Error Format:** RFC 7807 `application/problem+json` with `code` extension property.

---

## 1. Error Envelope & Domain Error Codes

All `4xx`/`5xx` responses return `ProblemDetails`:
```json
{
  "type": "https://auction-platform.local/errors/bid-too-low",
  "title": "Bid amount is too low",
  "status": 400,
  "detail": "Minimum next bid is 110.00.",
  "code": "BID_TOO_LOW",
  "currentPrice": 100.00,
  "minNextBid": 110.00
}
```

| HTTP Status | `code` | Trigger |
| :--- | :--- | :--- |
| `400` | `VALIDATION_ERROR` | FluentValidation field failure |
| `400` | `BID_TOO_LOW` | `amount < minNextBid` |
| `400` | `CANNOT_BID_OWN_LOT` | `buyerId == lot.SellerId` |
| `400` | `ALREADY_HIGHEST_BIDDER` | Manual bid by current leader |
| `400` | `AUCTION_NOT_ACTIVE` | Lot is `Scheduled`, `Ended`, `Sold`, `Unsold`, or `Cancelled` |
| `400` | `INSUFFICIENT_BALANCE` | Available wallet balance < required hold |
| `400` | `INVALID_FILE` | File > 5 MB or invalid image magic bytes |
| `401` | `UNAUTHORIZED` | Missing/expired/invalid JWT |
| `403` | `FORBIDDEN` | Accessing/modifying another user's resource |
| `404` | `NOT_FOUND` | Lot, invoice, or user not found |
| `409` | `CONCURRENCY_CONFLICT` | PostgreSQL `xmin` optimistic concurrency collision (`currentPrice` included) |
| `409` | `EMAIL_ALREADY_EXISTS` | Duplicate registration email |

---

## 2. REST Endpoints (`/api/v1`)

### 2.1 Identity & Wallet (`Identity` Module)

| Method | Endpoint | Auth | Request Body | Response (`200`/`201`) |
| :--- | :--- | :--- | :--- | :--- |
| `POST` | `/auth/register` | Public | `{ email, password, fullName, phone? }` | `201`: `{ userId, email, fullName }` |
| `POST` | `/auth/login` | Public | `{ email, password }` | `200`: `{ accessToken, expiresAt, user: { id, email, fullName } }` |
| `POST` | `/auth/logout` | Bearer | — | `204 No Content` |
| `GET` | `/profile` | Bearer | — | `200`: `{ id, email, fullName, phone, balance, heldBalance }` |
| `PUT` | `/profile` | Bearer | `{ fullName, phone? }` | `200`: updated profile |
| `POST` | `/profile/change-password` | Bearer | `{ currentPassword, newPassword }` | `204 No Content` |
| `POST` | `/profile/wallet/deposit` | Bearer | `{ amount }` (`> 0`) | `200`: `{ balance, heldBalance }` |
| `GET` | `/profile/wallet/transactions` | Bearer | `?page=1&pageSize=20` | `200`: paginated `WalletTransactionDto[]` |

### 2.2 Catalog & Lots (`Catalog` Module)

| Method | Endpoint | Auth | Query / Body | Response |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/categories` | Public | — | `200`: `[{ id, slug, nameEn, nameUk }]` |
| `GET` | `/lots` | Public | `?search=&categoryId=&status=Active,Scheduled&minPrice=&maxPrice=&sortBy=popularity\|priceAsc\|priceDesc\|endingSoon\|newest&page=1&pageSize=12` | `200`: `{ items, page, pageSize, totalCount, totalPages, serverTimeUtc }` |
| `GET` | `/lots/hot` | Public | `?limit=4` | `200`: `{ items: LotSummaryDto[], serverTimeUtc }` |
| `GET` | `/lots/{id}` | Public | `?trackView=true` | `200`: `LotDetailDto` (optionally increments `views_count`, includes `serverTimeUtc`, `minNextBid`, `images[]`, `attributes`) |
| `POST` | `/lots` | Bearer | `{ title, description, categoryId, itemCondition, attributes?, startPrice, bidStep, reservePrice?, buyNowPrice?, startsAt?, endsAt, softCloseEnabled }` | `201`: `LotDetailDto` |
| `PUT` | `/lots/{id}` | Bearer (Seller) | `{ title, description, categoryId, itemCondition, attributes?, startPrice, bidStep, reservePrice?, buyNowPrice?, startsAt?, endsAt, softCloseEnabled }` | `200`: updated `LotDetailDto` (allowed while `Scheduled` or 0-bid `Active`) |
| `DELETE` | `/lots/{id}` | Bearer (Seller) | — | `204 No Content` (cancels lot while `Scheduled` or 0-bid `Active`) |
| `POST` | `/lots/{id}/images` | Bearer (Seller) | `multipart/form-data` (`files[]`, max 5 MB each, `.jpg/.jpeg/.png/.webp`) | `201`: `LotImageDto[]` |
| `DELETE` | `/lots/{id}/images/{imageId}` | Bearer (Seller) | — | `204 No Content` |
| `GET` | `/profile/lots` | Bearer | `?page=1&pageSize=20` | `200`: paginated seller's lots |

### 2.3 Bidding & Proxy Bidding (`Bidding` Module)

| Method | Endpoint | Auth | Request Body | Response |
| :--- | :--- | :--- | :--- | :--- |
| `POST` | `/lots/{id}/bids` | Bearer | `{ amount }` | `200`: `{ bidId, lotId, currentPrice, currentWinnerId, endsAt, extended, bidsCount }` |
| `POST` | `/lots/{id}/proxy-bids` | Bearer | `{ maxAmount }` | `200`: `{ proxyBidId, lotId, maxAmount, currentPrice, isLeading, endsAt, extended }` |
| `POST` | `/lots/{id}/buy-now` | Bearer | — | `200`: `{ lotId, status: "Sold", finalPrice, invoiceId }` |
| `GET` | `/lots/{id}/bids` | Public | `?limit=20` | `200`: `[{ id, maskedBidder: "user_***a4f", amount, isAutoBid, createdAt }]` |
| `GET` | `/profile/active-bids` | Bearer | — | `200`: `[{ lotId, lotTitle, myHighestBid, myProxyMax?, currentPrice, endsAt, status: "Winning"\|"Outbid" }]` |

### 2.4 Billing, Simulated Payment Gateway & Escrow (`Billing` Module)

| Method | Endpoint | Auth | Request Body | Response |
| :--- | :--- | :--- | :--- | :--- |
| `GET` | `/invoices` | Bearer | — | `200`: `InvoiceSummaryDto[]` (buyer's won invoices & seller's sold invoices) |
| `GET` | `/invoices/{id}` | Bearer (Buyer/Seller) | — | `200`: `InvoiceDetailDto` (includes shipment & shipping instructions) |
| `POST` | `/invoices/{id}/pay` | Bearer (Buyer) | `{ cardholderName, email, cardNumber, expiry, cvv }` | `200`: `{ invoiceId, status: "PaidInEscrow", externalTransactionId }` (card data tokenized in mock gateway adapter, never stored in DB) |
| `POST` | `/webhooks/payments` | Gateway HMAC Header | `{ invoiceId, externalTransactionId, status, signature }` | `200`: `{ acknowledged: true }` |
| `POST` | `/invoices/{id}/ship` | Bearer (Seller) | `{ carrier, trackingNumber }` | `200`: updated `InvoiceDetailDto` (`status: "Shipped"`) |
| `POST` | `/invoices/{id}/confirm-delivery` | Bearer (Buyer) | — | `200`: updated `InvoiceDetailDto` (`status: "Completed"`) |

---

## 3. SignalR Hub Contract (`/hubs/auction`)

- **Authentication:** Optional for public lot-price viewing; **required** for user-specific `OutbidNotification` / `InvoiceCreated` via `?access_token=<jwt>`.
- **Client → Server Methods:**
  - `JoinLotGroup(string lotId)` — subscribes connection to `lot:{lotId}`.
  - `LeaveLotGroup(string lotId)` — unsubscribes connection from `lot:{lotId}`.
- **Server → Client Events:**
  - `BidPlaced` → `{ lotId, currentPrice, minNextBid, bidsCount, maskedBidder, isAutoBid, endsAt, extended, serverTimeUtc }`
  - `AuctionExtended` → `{ lotId, newEndsAt, serverTimeUtc }`
  - `AuctionEnded` → `{ lotId, status: "Sold"|"Unsold", finalPrice, winnerMasked }`
  - `OutbidNotification` (sent to `user:{outbidUserId}`) → `{ lotId, lotTitle, newPrice, serverTimeUtc }`
  - `InvoiceCreated` (sent to `user:{winnerId}`) → `{ invoiceId, lotId, lotTitle, totalAmount }`
- **Reconnect Sync:** On `onreconnected`, the Angular client re-invokes `JoinLotGroup(lotId)` and calls `GET /api/v1/lots/{id}` to guarantee zero missed state.

---

## 4. RabbitMQ Event Contracts

- **Exchange:** `auction.events` (`topic`, durable `true`).
- **Queue (`NotificationService`):** `notification.events` bound to `#`.

| Routing Key | Payload Fields |
| :--- | :--- |
| `bid.placed` | `lotId, lotTitle, currentPrice, minNextBid, bidsCount, winnerId, maskedBidder, isAutoBid, endsAt, extended, occurredAtUtc` |
| `bid.outbid` | `lotId, lotTitle, outbidUserId, newPrice, occurredAtUtc` |
| `auction.ended` | `lotId, lotTitle, sellerId, winnerId?, status, finalPrice?, occurredAtUtc` |
| `invoice.created` | `invoiceId, invoiceNumber, lotId, lotTitle, buyerId, totalAmount, occurredAtUtc` |
