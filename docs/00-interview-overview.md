# Pearl Interview Prep — Master Overview

> **Project:** Pearl Shop — a full-stack e-commerce reference app built to prepare you for Pearl's 6-round Senior Software Engineer interview.
> **Stack:** .NET Core Web API + React/Redux/TypeScript + SQLite (MSSQL-compatible SQL scripts included)
> **Culture tenet:** *Smart. Fun. Get things done.*

---

## How to Use This Project

1. **Open a doc file** in `docs/` based on what you want to revise
2. **Follow the code references** — each doc links to exact files/lines in this repo
3. **Run the app** — seeing it live cements the concepts
4. **Practice explaining out loud** — interviewers want your reasoning, not memorized definitions

### Quick Start

```powershell
# Terminal 1 — Backend
cd backend/PearlShop.Api
dotnet run

# Terminal 2 — Frontend
cd frontend/pearl-shop-web
npm run dev
```

- Backend API: `http://localhost:5289` (port may vary — check console)
- Frontend: `http://localhost:5173`
- Demo login: `demo@pearlshop.com` / `Demo@123`

---

## Documentation Map

| Doc | What You'll Learn | Pearl Round |
|-----|-------------------|-------------|
| [01-react.md](./01-react.md) | useState, useEffect, useMemo, React.memo, Redux, Router, lazy loading, error boundaries | Tech I, Tech II |
| [02-dotnet-oops.md](./02-dotnet-oops.md) | Encapsulation, inheritance, polymorphism, abstraction in C# | Tech I |
| [03-patterns-and-solid.md](./03-patterns-and-solid.md) | Repository, Unit of Work, Strategy, DI, SOLID | Tech I, Tech II |
| [04-database-sql.md](./04-database-sql.md) | Joins, subqueries, indexing, stored procs, ACID, normalization | Tech I, Tech II |
| [05-auth.md](./05-auth.md) | JWT flow, BCrypt, protected routes, token validation | Tech II |
| [06-infrastructure.md](./06-infrastructure.md) | Middleware pipeline, CORS, async/await, DI container | Tech II, Tech III |
| [07-system-design.md](./07-system-design.md) | Chat support system design, microservices, scaling | Tech III |
| [08-troubleshooting.md](./08-troubleshooting.md) | Production debugging methodology, incident stories | Tech II, Tech III |
| [09-algorithms-complexity.md](./09-algorithms-complexity.md) | Big-O, common patterns, live coding prep | Tech II |
| [10-interview-stories.md](./10-interview-stories.md) | STAR stories mapped to Pearl competencies | Competency rounds |

---

## Pearl's 6 Interview Rounds — What to Revise Where

### Technical I (45 min) — Fundamentals
- **React:** `docs/01-react.md` → hooks, Redux state design
- **OOPS:** `docs/02-dotnet-oops.md` → Product.cs, AuditableEntity.cs
- **SQL:** `docs/04-database-sql.md` → `database/scripts/02-queries.sql`

### Technical II (90 min) — Live Coding Full-Stack
- **Algorithms:** `docs/09-algorithms-complexity.md`
- **Full-stack flow:** Place an order end-to-end (CartPage → API → OrderService → DB)
- **AI workflow:** `docs/10-interview-stories.md` § AI Examples
- **Troubleshooting:** `docs/08-troubleshooting.md`

### Technical III (60 min) — System Design
- **Design prompt:** `docs/07-system-design.md` → "Design chat support for 10M users"
- **Architecture:** SOA, event-driven, CQRS patterns in doc

### Competency Rounds (2x)
- **STAR stories:** `docs/10-interview-stories.md`

### Culture, Values & Fit
- Pearl values: Smart, Fun, Get things done
- Prepare examples where you shipped fast WITHOUT cutting quality

---

## End-to-End Feature Walkthrough (Your Main Story)

> *"I built a product catalog with search, Redux cart, JWT auth, and transactional order placement."*

```
User clicks "Add to Cart"
  → ProductCard.tsx (React.memo + useCallback)
  → dispatch(addToCart) → cartSlice.ts (Redux)
  → Header shows updated count (useSelector)

User clicks "Place Order"
  → CartPage.tsx → api.orders.place()
  → POST /api/orders (JWT in Authorization header)
  → OrdersController → OrderService.PlaceOrderAsync()
  → Product.CanFulfill() + ReduceStock() (domain logic)
  → UnitOfWork.SaveChangesAsync() (ACID transaction)
  → SQLite persists order + reduces stock atomically
```

Study this flow until you can whiteboard it in 2 minutes.

---

## Project Structure

```
Pearl interview prepare/
├── docs/                          ← START HERE
├── backend/PearlShop.Api/
│   ├── Domain/                    ← Entities, OOP, business rules
│   ├── Application/               ← Services, DTOs, interfaces
│   ├── Infrastructure/            ← EF Core, repositories, JWT
│   ├── Controllers/               ← Thin HTTP layer
│   └── Middleware/                ← Global error handling
├── frontend/pearl-shop-web/
│   └── src/
│       ├── components/            ← Reusable UI (memo, error boundary)
│       ├── pages/                 ← Route-level components (hooks demo)
│       ├── store/                 ← Redux slices
│       └── services/              ← API client
└── database/scripts/              ← Raw SQL for interview revision
```
