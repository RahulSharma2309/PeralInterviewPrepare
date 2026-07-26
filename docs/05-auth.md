# Authentication & Authorization

> JWT-based auth flow implemented end-to-end. Follow the code path from LoginPage to OrdersController.

---

## Auth Flow Overview

```
┌──────────┐    POST /auth/login     ┌──────────────┐    BCrypt verify    ┌──────────┐
│  React   │ ──────────────────────> │ AuthController│ ───────────────> │  Users   │
│ LoginPage│                         │  AuthService  │                   │   table  │
│          │ <── JWT token ──────── │  TokenService │                   └──────────┘
└──────────┘                         └──────────────┘
     │                                       │
     │  Store token in localStorage          │ Generate signed JWT
     │                                       │ (userId, email, role)
     ▼
┌──────────┐    Authorization: Bearer xxx    ┌──────────────────┐
│ CartPage │ ──────────────────────────────> │ OrdersController │
│ checkout │                                 │ [Authorize]      │
└──────────┘                                 └──────────────────┘
```

---

## Backend: Registration & Login

### Password Hashing (Never Store Plain Text)

**File:** `backend/PearlShop.Api/Application/Services/AuthService.cs`

```csharp
// Registration — hash before storing
PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password)

// Login — verify against hash
BCrypt.Net.BCrypt.Verify(dto.Password, user.PasswordHash)
```

**Why BCrypt?**
- Adaptive — can increase work factor as hardware gets faster
- Built-in salt — prevents rainbow table attacks
- Industry standard for password storage

**Interview answer:** *"Never store plain text passwords. Never use MD5/SHA1 for passwords — they're too fast. BCrypt/Argon2 are designed to be slow."*

### JWT Token Generation

**File:** `backend/PearlShop.Api/Infrastructure/Services/TokenService.cs`

```csharp
var claims = new[]
{
    new Claim(ClaimTypes.NameIdentifier, userId.ToString()),
    new Claim(ClaimTypes.Email, email),
    new Claim(ClaimTypes.Role, role),
    new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())  // Unique token ID
};

var token = new JwtSecurityToken(
    issuer: "PearlShop",
    audience: "PearlShopUsers",
    claims: claims,
    expires: DateTime.UtcNow.AddHours(8),
    signingCredentials: credentials  // HMAC-SHA256
);
```

### JWT Structure

```
header.payload.signature

eyJhbGciOiJIUzI1NiJ9.eyJzdWIiOiIxIiwiZW1haWwiOi...}.SflKxwRJSMeKKF2QT4fwpMeJf36POk6yJV_adQssw5c
```

- **Header:** Algorithm (HS256)
- **Payload:** Claims (userId, email, role, exp)
- **Signature:** HMAC(header + payload, secret key) — tamper detection

---

## Backend: Token Validation (Middleware)

**File:** `backend/PearlShop.Api/Program.cs`

```csharp
builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,           // Must match our issuer
            ValidateAudience = true,         // Must match our audience
            ValidateLifetime = true,         // Check expiration
            ValidateIssuerSigningKey = true, // Verify signature
            ValidIssuer = "PearlShop",
            ValidAudience = "PearlShopUsers",
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey))
        };
    });
```

Every request to `[Authorize]` endpoints:
1. Extract `Authorization: Bearer <token>` header
2. Validate signature with secret key
3. Check expiration
4. Populate `HttpContext.User` with claims

### Protecting Endpoints

**File:** `backend/PearlShop.Api/Controllers/ApiControllers.cs`

```csharp
[Authorize]  // ← Requires valid JWT
public class OrdersController : ControllerBase
{
    // Extract userId from token claims — NOT from request body (security!)
    var userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
```

**Products and Auth endpoints are public** — no `[Authorize]` attribute.

---

## Frontend: Auth State Management

### Login Flow

**File:** `frontend/pearl-shop-web/src/store/authSlice.ts`

```typescript
export const loginUser = createAsyncThunk('auth/login', async ({ email, password }) => {
  const response = await api.auth.login(email, password);
  localStorage.setItem('token', response.token);  // Persist across page refresh
  return response;
});
```

### Sending Token with API Calls

**File:** `frontend/pearl-shop-web/src/services/api.ts`

```typescript
function getAuthHeaders(): HeadersInit {
  const token = localStorage.getItem('token');
  return {
    'Content-Type': 'application/json',
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
  };
}
```

Used by `api.orders.place()` and `api.orders.getMyOrders()`.

### Protected Routes (Frontend)

**File:** `frontend/pearl-shop-web/src/components/ProtectedRoute.tsx`

```typescript
export function ProtectedRoute({ children }) {
  const { user } = useAppSelector(state => state.auth);
  if (!user) return <Navigate to="/login" replace />;
  return <>{children}</>;
}
```

**Important:** Frontend protection is UX only! Backend `[Authorize]` is the real security gate.

---

## Auth vs Authorization

| Concept | Question | Implementation |
|---------|----------|---------------|
| **Authentication** | Who are you? | JWT login → claims |
| **Authorization** | What can you do? | `[Authorize(Roles = "Admin")]` |

Example extension for admin-only product management:

```csharp
[Authorize(Roles = "Admin")]
[HttpPost("products")]
public async Task<IActionResult> CreateProduct(...) { ... }
```

---

## Security Best Practices (Interview Points)

1. **HTTPS only** in production — prevents token interception
2. **Short token expiry** (8 hours here; refresh tokens for longer sessions)
3. **Never trust client-sent userId** — always read from validated JWT claims
4. **HttpOnly cookies** alternative to localStorage (prevents XSS token theft)
5. **CORS policy** restricts which origins can call API
6. **Rate limiting** on login endpoint (prevent brute force)

---

## Quick Revision Checklist

- [ ] Trace login flow: LoginPage → authSlice → API → AuthService → TokenService
- [ ] Explain why BCrypt, not SHA256 for passwords
- [ ] Explain JWT structure (header.payload.signature)
- [ ] Explain difference between auth (login) and authorization ([Authorize])
- [ ] Explain why userId comes from token claims, not request body
