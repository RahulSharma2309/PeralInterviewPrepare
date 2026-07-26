# System Design — Architecture & Scalability

> Tech III focus: design a chat support system for 10M monthly users. Practice whiteboarding this.

---

## Practice Prompt: Chat Support System (10M Monthly Users)

### Step 1: Requirements Clarification (Always Start Here!)

Ask the interviewer:

**Functional:**
- Real-time chat between customer and expert?
- AI bot first, escalate to human?
- File/image sharing?
- Chat history searchable?
- Multi-language support?

**Non-Functional:**
- Latency target? (< 200ms message delivery)
- Availability? (99.9% = 8.7 hours downtime/year)
- Concurrent connections? (estimate: 10M/month ≈ 330K/day ≈ 14K/hour peak ≈ 5K concurrent)
- Message retention period?

**Assumptions for this design:**
- Real-time bidirectional chat (customer ↔ expert/AI)
- AI handles 70% initially, escalates to human expert
- Text + images
- 5-year history retention
- 99.9% availability, < 200ms p95 latency

---

### Step 2: High-Level Architecture

```
┌─────────────┐     WebSocket/SSE     ┌──────────────────┐
│  React SPA  │ ◄──────────────────► │   API Gateway    │
│  (Customer) │                       │  (Rate Limiting) │
└─────────────┘                       └────────┬─────────┘
                                               │
                    ┌──────────────────────────┼──────────────────────────┐
                    │                          │                          │
             ┌──────▼──────┐          ┌────────▼────────┐       ┌───────▼───────┐
             │ Chat Service│          │  AI Agent Svc   │       │ Expert Service│
             │ (.NET Core) │          │  (LLM + RAG)    │       │ (.NET Core)   │
             └──────┬──────┘          └────────┬────────┘       └───────┬───────┘
                    │                          │                          │
             ┌──────▼──────┐          ┌────────▼────────┐       ┌───────▼───────┐
             │  Message    │          │ Vector DB       │       │ Expert Queue  │
             │  Queue      │          │ (Knowledge Base)│       │ (Redis)       │
             │ (Kafka/SB)  │          └─────────────────┘       └───────────────┘
             └──────┬──────┘
                    │
        ┌───────────┼───────────────┐
        │           │               │
  ┌─────▼────┐ ┌────▼─────┐  ┌─────▼──────┐
  │ Message  │ │ Redis    │  │ Analytics  │
  │ Store    │ │ (Presence│  │ (ClickHouse│
  │ (Cassandra│ │  Sessions│  │  / BigQuery│
  │ / Cosmos)│ │  Cache)  │  │  A/B tests)│
  └──────────┘ └──────────┘  └────────────┘
```

---

### Step 3: Component Deep-Dive

#### Real-Time Communication

| Approach | Pros | Cons | Our Choice |
|----------|------|------|------------|
| **WebSocket** | Bidirectional, low latency | Stateful connections, harder to scale | ✅ Primary |
| **SSE** | Simple, auto-reconnect | Server→client only | Fallback for notifications |
| **Long Polling** | Works everywhere | High overhead | Legacy fallback only |

**Scaling WebSockets:**
- Sticky sessions at load balancer OR
- Redis Pub/Sub for cross-server message routing
- Each chat server subscribes to channels for its connected users

#### Message Flow

```
Customer sends message
  → API Gateway (auth, rate limit)
  → Chat Service (validate, persist)
  → Publish to Kafka topic "chat.messages"
  → AI Agent Service consumes:
      → If confidence > threshold: respond via AI
      → If confidence < threshold: route to Expert Queue
  → Expert Service picks from queue (round-robin / skill-based)
  → Response delivered via WebSocket push
  → Persist message in Message Store
```

#### AI Integration (Pearl-Specific!)

```
Customer: "My dog ate chocolate, is it toxic?"
  → AI Agent receives message
  → RAG: search veterinary knowledge base (vector similarity)
  → LLM generates answer with retrieved context
  → Confidence score: 0.92 → auto-respond
  → If confidence < 0.7 → escalate to veterinary expert
```

---

### Step 4: Data Model

```sql
-- Conversations (chat sessions)
Conversations (Id, CustomerId, ExpertId, CategoryId, Status, CreatedAt)

-- Messages (time-series data — partition by date)
Messages (Id, ConversationId, SenderId, SenderType, Content, CreatedAt)
  -- Partition: monthly (10M users × avg 20 messages = 200M+/month)

-- Expert availability
Experts (Id, UserId, Categories[], Status, CurrentLoad)

-- AI escalation log (for analytics/A-B testing)
EscalationLog (Id, ConversationId, AiConfidence, EscalatedAt, Reason)
```

---

### Step 5: Bottleneck Analysis & Scaling

| Bottleneck | Symptom | Solution |
|-----------|---------|----------|
| WebSocket connections | Memory per connection (~10KB × 5K = 50MB/server) | Horizontal scale + Redis pub/sub |
| Message writes | DB write throughput | Cassandra/Cosmos DB (write-optimized), partition by date |
| AI latency | Slow responses (>2s) | Response streaming, cache common answers, model distillation |
| Expert matching | Long wait times | Priority queue, skill-based routing, surge pricing for experts |
| Hot conversations | Single thread contention | Partition key = ConversationId (all messages for one chat on same shard) |

### Scaling Strategy

| Users | Architecture |
|-------|-------------|
| 0-100K | Monolith + single DB (like our Pearl Shop!) |
| 100K-1M | Separate chat service, Redis cache, read replicas |
| 1M-10M | Event-driven (Kafka), dedicated message store, AI service |
| 10M+ | Multi-region, CDN, sharded DB, edge WebSocket servers |

---

## Architectural Patterns — Quick Reference

### Monolith vs Microservices

| | Monolith (Our Pearl Shop) | Microservices (Chat at Scale) |
|--|--------------------------|-------------------------------|
| Deployment | Single unit | Independent services |
| Complexity | Low | High (network, consistency) |
| Best for | MVP, small teams, <100K users | Large teams, independent scaling |
| Pearl context | Customer care stack likely evolving from monolith → services | |

**Interview answer:** *"I'd start with a well-structured monolith — clear layers, bounded contexts. Extract microservices when you have a specific scaling bottleneck or team ownership boundary, not prematurely."*

### Event-Driven Architecture

```
Order placed → Event: OrderCreated → [Inventory Service, Email Service, Analytics Service]
```

- **Pros:** Loose coupling, async processing, easy to add consumers
- **Cons:** Eventual consistency, harder debugging, need idempotent consumers
- **Tech:** Kafka, Azure Service Bus, RabbitMQ

### CQRS (Command Query Responsibility Segregation)

- **Commands:** Write operations (PlaceOrder) → optimized for writes
- **Queries:** Read operations (GetProducts) → optimized reads (denormalized views, read replicas)

Use when read/write patterns differ dramatically (chat: write messages, read history).

### Circuit Breaker Pattern

```csharp
// If AI service fails 5 times in 30 seconds → stop calling for 60 seconds
// Fall back to: queue for human expert
```

Prevents cascade failures. Libraries: Polly (.NET).

### Idempotency

```
POST /orders with Idempotency-Key: uuid-123
→ First call: creates order
→ Retry with same key: returns same order (no duplicate)
```

Critical for payment processing and order placement.

---

## Reliability Patterns

| Pattern | Purpose | Example |
|---------|---------|---------|
| **Retry with backoff** | Transient failures | DB connection timeout → retry 3x with exponential backoff |
| **Circuit breaker** | Prevent cascade | AI service down → route all to human |
| **Graceful degradation** | Partial functionality | AI unavailable → "Expert will respond shortly" |
| **Health checks** | Auto-recovery | K8s restarts unhealthy pods |
| **Bulkhead** | Isolate failures | Separate thread pools for chat vs analytics |

---

## A/B Testing Infrastructure

```
Feature Flag Service → "ai-v2-model" → 10% of conversations
  → Analytics pipeline tracks: resolution rate, escalation rate, CSAT
  → After 2 weeks: promote or rollback
```

Data pipeline: Events → Kafka → ClickHouse/BigQuery → Dashboard

---

## Mapping to Our Pearl Shop Project

| Pearl Shop (Monolith) | Chat System (Scale) |
|-----------------------|---------------------|
| OrdersController | ChatController + WebSocket hub |
| OrderService | ChatService + AIAgentService |
| UnitOfWork + EF Core | Message Store (Cassandra) + Event Bus |
| JWT Auth | Same + WebSocket auth handshake |
| ExceptionHandlingMiddleware | Same + distributed tracing |

---

## Quick Revision Checklist

- [ ] Practice whiteboarding chat system in 15 minutes
- [ ] Always start with requirements clarification
- [ ] Explain monolith → microservices evolution
- [ ] Name 3 reliability patterns with examples
- [ ] Explain how AI agent fits into chat architecture (Pearl-specific!)
