# 06 — Security, Validation & Logging Specification

> **Source of Truth:** Derived from `тз.docx` (§4.2, §4.5) and `записка.docx` (§3.4).

---

## 1. Defense-in-Depth Controls

| Layer | Control | Implementation |
| :--- | :--- | :--- |
| **Authentication** | Stateless JWT Bearer | HS256 signed token with `sub` (UserId), `email`, `name`, `jti`, `exp` (60 min default). Shared `Jwt:Secret`, `Jwt:Issuer`, `Jwt:Audience` across `CoreApi` and `NotificationService`. |
| **Password Storage** | Salted KDF | ASP.NET Core `PasswordHasher<User>` (PBKDF2 with HMAC-SHA512 & unique 128-bit salt per user). Zero plaintext storage. |
| **Password Policy** | Complexity enforcement | Minimum 8 characters, at least 1 uppercase, 1 lowercase, 1 digit. Enforced server-side via FluentValidation. |
| **SQL Injection** | Parameterized Queries | 100% of DB access via EF Core LINQ & parameterized queries; no raw string-interpolated SQL. |
| **XSS** | Output Escaping | Angular template interpolation auto-escapes DOM values; no `[innerHTML]` on user-supplied lot descriptions. |
| **CSRF** | Header-based Auth | JWT sent via `Authorization: Bearer <token>` header (never cookies). |
| **CORS** | Strict Origin Whitelist | Explicit `WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod().AllowCredentials()` (required for SignalR WebSockets). Never `AllowAnyOrigin()` with credentials. |
| **Transport** | TLS 1.2+ | Enforced in production reverse proxy / Kestrel HTTPS termination (`WSS` for SignalR). |

---

## 2. Media Upload Security (`FR-2-2`, `тз.docx` §4.5.1)

- **Allowed Extensions:** `.jpg`, `.jpeg`, `.png`, `.webp`.
- **Max File Size:** `5 MB` (`5 * 1024 * 1024` bytes) per file, enforced at both Kestrel/multipart limit and Application validator.
- **Magic-Byte Verification:** Inspect the first bytes of the uploaded stream (JPEG `FF D8 FF`, PNG `89 50 4E 47`, WEBP `52 49 46 46 ... 57 45 42 50`) rather than trusting `Content-Type` or extension alone.
- **Storage Naming:** Discard original filename; store as `{Guid.NewGuid()}{ext}` under `uploads/lots/{lotId}/`.

---

## 3. PCI-DSS Payment Boundary (`NFR-5`, `записка.docx` §3.4)

- `CoreApi` **never** writes `cardNumber` or `cvv` to PostgreSQL or `.log` files.
- `POST /api/v1/invoices/{id}/pay` forwards card inputs to `IPaymentGatewayClient` (the Simulated Gateway), which validates format (Luhn/expiry/CVV), generates a `gateway_token` + `external_transaction_id`, and dispatches an HMAC-SHA256 signed webhook to `POST /api/v1/webhooks/payments`.
- Serilog masks/excludes sensitive properties and never logs request bodies for `/auth/*` or `/invoices/*/pay`.

---

## 4. Structured Logging (`.log` Output — `тз.docx` §4.5.2)

- **Library:** `Serilog.AspNetCore` across `CoreApi`, `NotificationService`, and `AuctionWorker`.
- **Sinks:**
  - Console sink (structured output for `docker compose logs`).
  - Rolling file sink writing `.log` files to `logs/{service}-.log` (daily rolling).
