# StoneHub — Backend (StoneHub.Api)

> .NET modular-monolith API for a marble & granite marketplace connecting
> dealers / wholesalers / manufacturers (sellers) with buyers (retail, builders,
> architects, contractors, shop owners).

Read **`ARCHITECTURE.md`** first — it records the decisions behind this design.

---

## Applicable rules

Claude must read these before any task. They live in `.claude/rules/`.

### Universal (always apply)
- `.claude/rules/universal/engineering-principles.md`
- `.claude/rules/universal/working-with-claude.md`

### Stack
- `.claude/rules/stacks/dotnet.md`  (.NET / ASP.NET Core / modular monolith / CQRS)

---

## Stack versions (pinned)

- **.NET 10** (`net10.0`), ASP.NET Core Web API, C# 13
- **EF Core** + **PostgreSQL 16** (one DB, one schema per module)
- **MediatR** — CQRS command/query dispatch
- **FluentValidation** — via a MediatR `ValidationBehavior` pipeline
- **Serilog + OpenTelemetry** — structured logging / tracing
- **In-memory cache** (`IMemoryCache`) — Redis descoped for v1
- **Cloudflare R2** (S3-compatible, `AWSSDK.S3`) — media blob storage (presigned direct uploads)
- **Hangfire** — background jobs (Postgres-backed storage)
- JWT access + refresh tokens (Identity module) — **email + password auth only**

> **v1 scope:** Redis, SMS/OTP, email OTP, Google OAuth, and push notifications are
> **descoped** — see `../task.md` → "Descoped for v1". **Note:** chat/Messaging was
> originally descoped but has since been **reinstated** and shipped as HTTP poll-based
> chat (no SignalR).

---

## Architecture — modular monolith

One deployable API, split into modules with **hard boundaries** (own domain model, own
schema; communicate via domain events / published interfaces — never direct cross-module
table access).

| Module | Responsibility | Status |
|---|---|---|
| Identity | Users, sellers, buyers, wholesalers, auth (JWT + refresh), roles, profile edit | built |
| Catalog | Products, listings, categories (DB taxonomy), stock, search (`pg_trgm`) | built |
| Media | Photo/video upload orchestration (metadata; files in R2) | built |
| Inquiries | Seller→wholesaler wholesale inquiries (status state machine) | built |
| Messaging | In-app poll-based chat (Buyer↔Seller, Seller↔Wholesaler) — *reinstated* | built |
| Locations | Address reference data: countries, ISO states, districts, India Post PIN → locality lookup | built (B1) |
| Requirement | Buyer requirements, seller quotations/offers | planned |
| Trust | Reviews, ratings, seller verification | planned |
| Admin | Cross-module moderation views | planned |
| Billing | Free / Basic / Premium plans, Razorpay recurring payments, plan checks | built — **paused since 2026-12-24**, see below |
| Advertising | Promoted (Sponsored) listings for Premium owners | built — **paused since 2026-12-24**, see below |
| Notifications | Device tokens and push notifications for new chat messages | built |
| Moderation | Reports about listings/users (admin queue, API only) and user blocks (`IBlockList`) | built |

> **Subscriptions are paused** (payment KYC pending). `/api/v1/billing` and `/api/v1/advertising`
> are commented out (404), and `UnrestrictedPlanEntitlements` lets every owner list, chat and answer
> inquiries for free. The modules, tables, migrations and tests stay, so don't delete them as dead
> code. Every spot to restore is marked `SUBSCRIPTIONS PAUSED`, including the smoke check in
> `deploy/deploy.sh`. Steps: `../task.md` → "Resume here".

> **Account deletion** (`POST /api/v1/auth/me/delete`) runs every module's `IUserDataEraser`, then
> deletes the login last so a failed run can be retried. **A module that stores user data must
> register an eraser**, and `StoneHub.Web/delete-account.html` + `privacy.html` must stay true.
>
> **Blocks work both ways:** anything that shows one user's content to another, or lets them make
> contact, checks `IBlockList` (published from `Moderation.Domain` to avoid a project cycle).

Each module = **Domain** (entities, VOs, events, repo interfaces) + **Application**
(CQRS handlers, validators, DTOs, service interfaces) + **Infrastructure** (EF Core
`DbContext`, configs, repo/service impls, DI). Dependencies point inward. Shared
primitives (`Entity`, `AggregateRoot`, `ValueObject`, `Result`, `IDomainEvent`,
`ValidationBehavior`) live in `SharedKernel`.

---

## Project structure

```
StoneHub/
├── ARCHITECTURE.md
├── docker-compose.yml                 # postgres:16 (stonehub)
└── StoneHub/
    ├── StoneHub.slnx
    └── src/
        ├── Api/StoneHub.Api/           # controllers, Program.cs, appsettings
        ├── BuildingBlocks/SharedKernel/
        └── Modules/
            └── <Module>/
                ├── <Module>.Domain/
                ├── <Module>.Application/
                └── <Module>.Infrastructure/
```

---

## Commands

```bash
# Database (Postgres 16)
docker-compose up -d

# Build / run / test  (from StoneHub/)
dotnet build                                  # warnings are errors
dotnet run   --project src/Api/StoneHub.Api
dotnet test

# EF migrations (per module — never edit a shipped migration; add a new one)
dotnet ef migrations add <Name> --project src/Modules/<Module>/<Module>.Infrastructure
dotnet ef database update       --project src/Modules/<Module>/<Module>.Infrastructure
```

---

## Domain glossary (use these words)

- **Seller** — dealer / wholesaler / manufacturer who lists stock
- **Buyer** — retail, builder, architect, contractor, shop owner
- **Listing / Product** — a slab/material offered by a seller
- **Requirement** — a buyer-posted need; sellers respond with **Quotations**
- **Verification** — seller trust badge (Trust module)
- **Sponsored listing** — a promoted listing, a Premium feature (Advertising module; paused)

---

## The contract with StoneHub.Mobile

The API **generates the OpenAPI spec**; the mobile app generates its typed client from
it. **The spec is the contract, not shared code.** A DTO / route / status-code change is
a contract change — flag it; don't silently reshape a `v1` response.

---

## Project-specific "never do"

- Do not cross module boundaries — no other module's tables/`DbContext`/entities/repos.
  Use domain events or a published interface.
- Do not throw for expected business failures — return `Result` / `Result<T>`.
- Do not put business logic in controllers or data access in handlers.
- Do not edit a migration that has shipped — add a new one.
- Do not break the OpenAPI contract with the mobile app silently.
- (Full list in `.claude/rules/stacks/dotnet.md` → "Stack-specific never-do".)
