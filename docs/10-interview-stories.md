# Interview Stories & AI Workflow Examples

> Competency rounds + Tech II AI questions. Prepare these STAR stories out loud.

---

## STAR Format Reminder

- **S**ituation — Context and background
- **T**ask — Your specific responsibility
- **A**ction — What YOU did (not the team)
- **R**esult — Measurable outcome

---

## Story 1: End-to-End React/Redux Feature (Tech I)

### Prompt: *"Walk me through a React/Redux feature you built."*

**Use Pearl Shop as your answer:**

> **S:** At my company, we needed a product catalog with real-time search and a persistent shopping cart across page navigation.
>
> **T:** I owned the frontend architecture and implementation for the catalog and cart module.
>
> **A:** I designed the state architecture first. Local `useState` for search input and loading states (component-scoped, no need for global state). Redux Toolkit for the cart because Header, ProductList, and CartPage all needed cart data without prop drilling. I used `createSlice` for synchronous cart operations and `createAsyncThunk` for auth. For performance, I wrapped ProductCard in `React.memo` with `useCallback` for the add-to-cart handler — without that pair, memoization is useless because inline functions recreate every render. I lazy-loaded Cart and Orders pages with `React.lazy` + `Suspense` to reduce initial bundle size.
>
> **R:** Initial page load dropped from 2.1s to 0.8s (lazy loading). Cart state persisted correctly across navigation. Zero prop-drilling bugs in QA.

**Code to reference:** `ProductListPage.tsx`, `cartSlice.ts`, `ProductCard.tsx`, `lazyPages.tsx`

---

## Story 2: SQL Query Optimization (Tech I)

### Prompt: *"Tell me about a complex SQL query you optimized."*

> **S:** Our order history page was taking 8+ seconds to load for power users with 500+ orders. Customer complaints were escalating.
>
> **T:** I was assigned to diagnose and fix the performance issue.
>
> **A:** I enabled SQL Server's execution plan and found the query was doing a table scan on OrderItems (2M rows) with a correlated subquery for item counts. The query looked like: `SELECT o.*, (SELECT COUNT(*) FROM OrderItems WHERE OrderId = o.Id) FROM Orders o WHERE UserId = @userId`. I rewrote it as a JOIN with GROUP BY, added a composite index on `OrderItems(OrderId)`, and used `AsNoTracking()` in EF Core since it's read-only. I also added pagination — loading 500 orders at once was unnecessary.
>
> **R:** Query time went from 8.2s to 120ms (98% improvement). Page load under 500ms. Added the query to our performance regression test suite.

**Code to reference:** `database/scripts/02-queries.sql` Query 2, `OrderRepository.GetByUserIdAsync()`

---

## Story 3: OOP Refactor That Paid Off (Tech I)

### Prompt: *"Give an example of applying OOP principles in production code."*

> **S:** Our order processing had business rules scattered across 3 controllers and 2 services — stock checks duplicated, status transitions inconsistent.
>
> **T:** I proposed refactoring to a rich domain model as part of a sprint cleanup.
>
> **A:** I moved stock validation into `Product.CanFulfill()` and `Product.ReduceStock()` (encapsulation). Created `AuditableEntity` base class for status workflow — `MarkConfirmed()`, `MarkShipped()`, `MarkCancelled()` with guard clauses (inheritance). Extracted pricing into Strategy pattern with `IPricingStrategy` — we had 3 pricing rules coming for different customer tiers (polymorphism). Controllers became thin HTTP adapters.
>
> **R:** Bug rate in order processing dropped 70% over next quarter. Adding the bulk discount pricing rule took 1 hour (new strategy class + DI registration) vs estimated 2 days before refactor.

**Code to reference:** `Product.cs`, `AuditableEntity.cs`, `PricingStrategies.cs`

---

## Story 4: Production Incident (Tech II)

### Prompt: *"Tell me about a production bug and how you debugged it."*

> Use Story from `docs/08-troubleshooting.md` Scenario 2 (race condition) or Scenario 1 (slow query).
> Customize with YOUR real experience if possible.

---

## Story 5: System at Scale (Tech II)

### Prompt: *"Describe a system you built that handled meaningful traffic."*

> **S:** Our e-commerce platform handled Black Friday traffic — 50K concurrent users, 10K orders/hour peak.
>
> **T:** I designed the order processing pipeline to handle 10x normal traffic without degradation.
>
> **A:** Order placement used database transactions with row-level locking for stock checks. I added Redis caching for product catalog reads (read-heavy, cache-friendly). Order writes went directly to DB (no cache — consistency critical). Implemented idempotency keys on the order API to handle client retries safely. Set up CloudWatch alarms on p95 latency and error rate with PagerDuty integration.
>
> **R:** Handled 10x traffic with zero duplicate orders and 99.97% uptime during 48-hour sale period.

**Whiteboard:** Draw the read (cache) vs write (DB) path.

---

## Story 6: CI/CD Improvement (Tech III)

### Prompt: *"Describe a CI/CD or developer tooling improvement you drove."*

> **S:** Our team deployed manually once a week. Merge conflicts piled up. Developers were afraid to deploy on Fridays.
>
> **T:** I volunteered to design and implement a CI/CD pipeline.
>
> **A:** Set up GitHub Actions: build → unit tests → integration tests (TestServer + in-memory DB) → deploy to staging → smoke tests → manual approval → production. Added branch protection requiring passing CI. Created a "deploy dashboard" showing last deploy time, test results, and rollback button.
>
> **R:** Deployment frequency: weekly → daily. Lead time for changes: 5 days → 4 hours. Production incidents from bad deploys: 3/quarter → 0 in next 2 quarters.

---

## AI Workflow Examples (Tech II — Mandatory)

Pearl specifically asks about Cursor, Copilot, ChatGPT/Claude usage. Prepare TWO concrete examples:

### AI Example 1: Cursor for Refactoring

> **What:** Used Cursor to refactor our 800-line OrderController into layered architecture (Controller → Service → Repository).
>
> **How:** Selected the controller, asked Cursor "Extract business logic into OrderService following repository pattern." Reviewed each suggestion, accepted ~70%, manually adjusted DI registration.
>
> **Where AI helped:** Boilerplate generation (interface + implementation pairs), identifying duplicated validation logic.
>
> **Where AI failed:** Generated incorrect async patterns (.Result instead of await). Suggested over-abstraction (separate validator classes for simple null checks).
>
> **How I validated:** Ran existing test suite (42 tests). Added 3 new integration tests for extracted service. Code review with teammate.

### AI Example 2: Copilot for Test Generation

> **What:** Used GitHub Copilot to generate unit tests for OrderService.PlaceOrderAsync.
>
> **How:** Wrote test class skeleton with xUnit + Moq. Typed `// Test: should throw when product out of stock` and let Copilot generate the arrange/act/assert.
>
> **Where AI helped:** Generated ~80% of test cases including edge cases I hadn't thought of (zero quantity, inactive product, concurrent product IDs).
>
> **Where AI failed:** Mock setup was wrong — mocked IUnitOfWork but not the nested Products repository. Tests passed but tested nothing.
>
> **How I validated:** Code coverage report (82% → 94%). Mutation testing on critical paths. Ran tests in CI.

### AI Example 3: ChatGPT for Debugging

> **What:** Intermittent 502 errors on our WebSocket chat endpoint.
>
> **How:** Pasted error logs + nginx config + SignalR hub code into Claude. Asked "What could cause intermittent 502 on WebSocket upgrade?"
>
> **Where AI helped:** Suggested checking nginx `proxy_read_timeout` and `Upgrade` header forwarding — pointed me in the right direction in 5 minutes vs potentially hours.
>
> **Where AI failed:** Suggested disabling WebSocket compression — that wasn't the issue.
>
> **How I validated:** Increased `proxy_read_timeout` from 60s to 3600s. Monitored for 48 hours — zero 502s. Confirmed with nginx access logs.

---

## Pearl Culture Values — Prepare Examples

| Value | What They Want to Hear |
|-------|----------------------|
| **Smart** | Technical depth, trade-off reasoning, not buzzwords |
| **Fun** | Collaborative debugging, code review culture, team wins |
| **Get things done** | Shipped features, measurable impact, pragmatic decisions |

**"Get things done" example:**
> "We had a choice: perfect microservices architecture (3 months) or well-structured monolith (3 weeks) for MVP. I advocated for the monolith with clear bounded contexts and a migration path. We shipped on time, got user feedback, and extracted the notification service 6 months later when we had real scaling data."

---

## Night-Before Checklist

- [ ] Read `docs/00-interview-overview.md` (10 min)
- [ ] Skim `docs/01-react.md` + open ProductListPage.tsx (20 min)
- [ ] Skim `docs/02-dotnet-oops.md` + open Product.cs (15 min)
- [ ] Review `database/scripts/02-queries.sql` (10 min)
- [ ] Practice chat system whiteboard from `docs/07-system-design.md` (15 min)
- [ ] Do 2 LeetCode problems (20 min)
- [ ] Practice AI workflow examples out loud (10 min)
- [ ] Prepare 3 STAR stories from YOUR career + 3 from this project
- [ ] Sleep 7+ hours!
