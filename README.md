# Pearl Shop — Interview Prep Project

A full-stack e-commerce reference application built to prepare for **Pearl's Senior Software Engineer** interview. Every concept maps to real, runnable code.

## Stack

| Layer | Technology |
|-------|-----------|
| Backend | .NET 10 Web API, EF Core, JWT, BCrypt |
| Frontend | React 18, Redux Toolkit, TypeScript, React Router |
| Database | SQLite (dev) + MSSQL-compatible SQL scripts |
| Patterns | Repository, Unit of Work, Strategy, DI, Middleware |

## Quick Start

```powershell
# Backend (Terminal 1)
cd backend/PearlShop.Api
dotnet run

# Frontend (Terminal 2)
cd frontend/pearl-shop-web
npm install
npm run dev
```

- Frontend: http://localhost:5173
- Backend API: http://localhost:5064 (check console for actual port)
- Demo login: `demo@pearlshop.com` / `Demo@123`

## Documentation (Start Here!)

Open the `docs/` folder — each file covers one interview topic with code references:

| File | Topic |
|------|-------|
| [00-interview-overview.md](docs/00-interview-overview.md) | Master guide + Pearl round mapping |
| [01-react.md](docs/01-react.md) | useState, useEffect, useMemo, React.memo, Redux, Router |
| [02-dotnet-oops.md](docs/02-dotnet-oops.md) | Encapsulation, Inheritance, Polymorphism, Abstraction |
| [03-patterns-and-solid.md](docs/03-patterns-and-solid.md) | Repository, Unit of Work, Strategy, SOLID |
| [04-database-sql.md](docs/04-database-sql.md) | Joins, indexing, ACID, normalization, stored procs |
| [05-auth.md](docs/05-auth.md) | JWT flow, BCrypt, protected routes |
| [06-infrastructure.md](docs/06-infrastructure.md) | Middleware, DI, CORS, CI/CD |
| [07-system-design.md](docs/07-system-design.md) | Chat support system for 10M users |
| [08-troubleshooting.md](docs/08-troubleshooting.md) | Production debugging methodology |
| [09-algorithms-complexity.md](docs/09-algorithms-complexity.md) | Big-O, live coding patterns |
| [10-interview-stories.md](docs/10-interview-stories.md) | STAR stories + AI workflow examples |

## How to Study

1. Pick a doc file based on which interview round is next
2. Read the concept explanation
3. Open the referenced source file in the codebase
4. Trace the code while explaining the concept out loud
5. Run the app and interact with the feature (add to cart, checkout, login)

## Project Structure

```
├── docs/                    ← Interview preparation guides
├── backend/PearlShop.Api/   ← .NET Core API
│   ├── Domain/              ← Entities, OOP, business rules
│   ├── Application/         ← Services, DTOs, pricing strategies
│   ├── Infrastructure/      ← EF Core, repositories, JWT
│   ├── Controllers/         ← Thin HTTP layer
│   └── Middleware/          ← Global error handling
├── frontend/pearl-shop-web/ ← React + Redux + TypeScript
│   └── src/
│       ├── components/      ← ProductCard (memo), ErrorBoundary
│       ├── pages/           ← Hooks demo (useState, useEffect, etc.)
│       ├── store/           ← Redux slices (cart, auth)
│       └── services/        ← API client
└── database/scripts/        ← Raw SQL for revision
```

Good luck with your Pearl interview!
