# React, Redux & TypeScript — Complete Reference

> Every concept below maps to **real code in this project**. Open the referenced file as you read.

---

## Table of Contents

1. [Component Lifecycle (Modern Hooks Model)](#1-component-lifecycle)
2. [useState — Local Component State](#2-usestate)
3. [useEffect — Side Effects](#3-useeffect)
4. [useMemo — Expensive Computation Caching](#4-usememo)
5. [useCallback — Stable Function References](#5-usecallback)
6. [React.memo — Prevent Unnecessary Re-renders](#6-reactmemo)
7. [Fragment — Group Without Extra DOM](#7-fragment)
8. [Redux State Management](#8-redux)
9. [React Router — Navigation & Routes](#9-react-router)
10. [Lazy Loading & Code Splitting](#10-lazy-loading)
11. [Error Boundaries](#11-error-boundaries)
12. [TypeScript Patterns](#12-typescript)

---

## 1. Component Lifecycle

### Old vs New Mental Model

In **class components**, lifecycle was explicit: `componentDidMount`, `componentDidUpdate`, `componentWillUnmount`.

In **functional components + hooks**, lifecycle is expressed through `useEffect`:

| Class Lifecycle | Hooks Equivalent |
|---------------|------------------|
| `componentDidMount` | `useEffect(() => { ... }, [])` — empty deps |
| `componentDidUpdate` | `useEffect(() => { ... }, [dep])` — runs when dep changes |
| `componentWillUnmount` | `useEffect(() => { return () => cleanup }, [])` — cleanup function |

### Where in Our Code

**File:** `frontend/pearl-shop-web/src/pages/ProductListPage.tsx`

```typescript
useEffect(() => {
  // MOUNT + UPDATE: runs on first render AND whenever `search` changes
  fetchProducts();
  return () => { cancelled = true; };  // UNMOUNT cleanup
}, [search]);
```

**Interview answer:** *"I think in terms of effects now, not lifecycle methods. Mount = effect with empty deps. Update = effect with specific deps. Unmount = cleanup return function."*

---

## 2. useState

### What It Is

`useState` creates **local, component-scoped state** that triggers a re-render when updated.

### When to Use useState (vs Redux)

| Use `useState` | Use Redux |
|----------------|-----------|
| Form inputs, toggles, modals | Cart shared across many pages |
| Loading/error for a single page | Auth user session |
| Search filter on one page | Data needed by distant components |
| UI-only state (expanded/collapsed) | State that survives route navigation |

### Where in Our Code

**File:** `frontend/pearl-shop-web/src/pages/ProductListPage.tsx` (lines 24-27)

```typescript
const [products, setProducts] = useState<Product[]>([]);
const [search, setSearch] = useState('');
const [loading, setLoading] = useState(true);
const [error, setError] = useState<string | null>(null);
```

**Why not Redux for search?** Only `ProductListPage` cares about the search term. Putting it in Redux would cause unnecessary re-renders in Header, Cart, etc.

**File:** `frontend/pearl-shop-web/src/pages/CartPage.tsx` — checkout form state:

```typescript
const [address, setAddress] = useState('');
const [checkoutLoading, setCheckoutLoading] = useState(false);
```

**Interview answer:** *"I use useState for ephemeral, component-local UI state. I promote to Redux when multiple unrelated components need the same data or when state must persist across routes — like our shopping cart."*

### Important Rules

1. **Never mutate state directly:** `products.push(x)` ❌ → `setProducts([...products, x])` ✅
2. **State updates are async:** Don't read new value immediately after `setState`
3. **Functional updates:** `setCount(prev => prev + 1)` when new state depends on old

---

## 3. useEffect

### What It Is

`useEffect` runs **side effects** after render — things that touch the outside world:
- API calls
- Subscriptions (WebSocket, event listeners)
- DOM manipulation
- Timers

### The Dependency Array — CRITICAL for Interviews

```typescript
useEffect(() => { ... }, []);       // Run ONCE on mount
useEffect(() => { ... }, [search]); // Run on mount + when search changes
useEffect(() => { ... });           // Run on EVERY render (almost never want this)
```

### Where in Our Code

**File:** `frontend/pearl-shop-web/src/pages/ProductListPage.tsx`

```typescript
useEffect(() => {
  let cancelled = false;  // Cancellation flag

  async function fetchProducts() {
    setLoading(true);
    try {
      const data = await api.products.getAll(search || undefined);
      if (!cancelled) setProducts(data);  // Only update if still mounted
    } catch (err) {
      if (!cancelled) setError(...);
    } finally {
      if (!cancelled) setLoading(false);
    }
  }

  fetchProducts();

  // CLEANUP — prevents "Can't perform state update on unmounted component" warning
  return () => { cancelled = true; };
}, [search]);
```

### Common Interview Questions

**Q: What happens if you forget the dependency array?**
A: Effect runs after every render → infinite loop if effect sets state.

**Q: Can useEffect be async directly?**
A: No. `useEffect(async () => {})` returns a Promise, not a cleanup function. Define async function inside and call it.

**Q: useEffect vs useLayoutEffect?**
A: `useLayoutEffect` runs synchronously after DOM mutations but before browser paint. Use for measuring DOM or preventing visual flicker. We use `useEffect` for API calls (doesn't block paint).

**File:** `frontend/pearl-shop-web/src/pages/OrdersPage.tsx` — simpler mount-only effect:

```typescript
useEffect(() => {
  api.orders.getMyOrders()
    .then(setOrders)
    .catch(err => setError(...))
    .finally(() => setLoading(false));
}, []);  // Empty deps = fetch once on mount
```

---

## 4. useMemo

### What It Is

`useMemo` **caches the result of an expensive computation** between renders. Only recalculates when dependencies change.

### When to Use

✅ Filtering/sorting large lists
✅ Derived data from props/state
✅ Creating objects passed to memoized children

❌ Simple arithmetic (`a + b`)
❌ Premature optimization on small lists

### Where in Our Code

**File:** `frontend/pearl-shop-web/src/pages/ProductListPage.tsx`

```typescript
const filteredProducts = useMemo(() => {
  if (!search.trim()) return products;
  const term = search.toLowerCase();
  return products.filter(
    p => p.name.toLowerCase().includes(term) ||
         p.description.toLowerCase().includes(term)
  );
}, [products, search]);
```

**Without useMemo:** Every keystroke in search input re-renders ProductListPage AND re-filters the entire array, even if `products` hasn't changed.

**With useMemo:** Filter only re-runs when `products` or `search` actually changes.

### useMemo vs useCallback

| Hook | Caches | Returns |
|------|--------|---------|
| `useMemo` | Computation result | A **value** |
| `useCallback` | Function itself | A **function reference** |

---

## 5. useCallback

### What It Is

Returns a **memoized version of a callback** that only changes when dependencies change.

### Why It Matters with React.memo

If you pass an inline function to a memoized child, the function is recreated every render → child re-renders anyway → `React.memo` is useless.

### Where in Our Code

**File:** `frontend/pearl-shop-web/src/pages/ProductListPage.tsx`

```typescript
const handleAddToCart = useCallback((product: Product) => {
  dispatch(addToCart({ product }));
}, [dispatch]);
```

This stable reference is passed to:

**File:** `frontend/pearl-shop-web/src/components/ProductCard.tsx`

```typescript
export const ProductCard = memo(ProductCardComponent);
// onAddToCart reference stays same → ProductCard skips re-render
```

**Interview answer:** *"useCallback keeps function identity stable. Combined with React.memo on child components, it prevents cascade re-renders when parent state changes unrelated to that child."*

---

## 6. React.memo

### What It Is

Higher-order component that **skips re-rendering** if props haven't changed (shallow comparison).

### Where in Our Code

**File:** `frontend/pearl-shop-web/src/components/ProductCard.tsx`

```typescript
function ProductCardComponent({ product, onAddToCart }: ProductCardProps) {
  // renders product card UI
}

export const ProductCard = memo(ProductCardComponent);
```

### When to Use React.memo

✅ Pure presentational components rendered in lists
✅ Components receiving stable props but under frequently updating parents
✅ Components with expensive render logic

❌ Components that always receive new props
❌ Top-level components (minimal benefit)
❌ Before profiling (premature optimization)

### Rendering Performance Checklist (Interview Gold)

1. `React.memo` on list item components
2. `useCallback` for handlers passed to memoized children
3. `useMemo` for derived data
4. `key={product.id}` on list items (never index!)
5. Lazy load route-level components
6. Redux selectors — don't select entire store

---

## 7. Fragment

### What It Is

`<>...</>` (Fragment) groups multiple elements **without adding an extra DOM node**.

### Why It Matters

Invalid HTML: `<tr>` directly inside `<div>` when you need multiple rows.
Solution: Fragment keeps valid HTML structure.

### Where in Our Code

**File:** `frontend/pearl-shop-web/src/pages/ProductListPage.tsx`

```typescript
return (
  <Fragment>
    <header className="page-header">...</header>
    <div className="product-grid">...</div>
    {filteredProducts.length === 0 && <p>...</p>}
  </Fragment>
);
```

Could also write `<>...</>` — identical, shorter syntax.

**Interview answer:** *"Fragments avoid unnecessary wrapper divs that can break CSS layouts like flexbox/grid or CSS selectors."*

---

## 8. Redux

### Why Redux in This Project

The **shopping cart** is the textbook Redux case:
- Header needs cart count
- ProductList needs "Add to Cart"
- CartPage needs full cart state
- Checkout clears cart

Without Redux = prop drilling through 4 levels or React Context with performance issues.

### Architecture

```
Component → dispatch(action) → Reducer → New State → useSelector → Re-render
```

### Store Setup

**File:** `frontend/pearl-shop-web/src/store/store.ts`

```typescript
export const store = configureStore({
  reducer: {
    cart: cartReducer,
    auth: authReducer,
  },
});
```

### Cart Slice — Synchronous State

**File:** `frontend/pearl-shop-web/src/store/cartSlice.ts`

Key concepts:
- **`createSlice`** — generates actions + reducer together (Redux Toolkit)
- **Immer inside RTK** — you can write `state.items.push(...)` — Immer makes it immutable
- **Derived totals** — recalculated in reducer, not in components

```typescript
addToCart: (state, action) => {
  const existing = state.items.find(i => i.product.id === action.payload.product.id);
  if (existing) {
    existing.quantity += action.payload.quantity ?? 1;
  } else {
    state.items.push({ product: action.payload.product, quantity: ... });
  }
  // Recalculate totals
  state.totalItems = state.items.reduce(...);
  state.totalPrice = state.items.reduce(...);
},
```

### Auth Slice — Async Thunks

**File:** `frontend/pearl-shop-web/src/store/authSlice.ts`

```typescript
export const loginUser = createAsyncThunk(
  'auth/login',
  async ({ email, password }, { rejectWithValue }) => {
    const response = await api.auth.login(email, password);
    localStorage.setItem('token', response.token);
    return response;
  }
);
```

**Async lifecycle in reducer:**
- `loginUser.pending` → set status = 'loading'
- `loginUser.fulfilled` → set user, status = 'succeeded'
- `loginUser.rejected` → set error, status = 'failed'

### Typed Hooks

**File:** `frontend/pearl-shop-web/src/store/hooks.ts`

```typescript
export const useAppDispatch = () => useDispatch<AppDispatch>();
export const useAppSelector: TypedUseSelectorHook<RootState> = useSelector;
```

Usage in components:

```typescript
const { items, totalPrice } = useAppSelector(state => state.cart);
const dispatch = useAppDispatch();
dispatch(addToCart({ product }));
```

### State Design Decision (Interview Story)

*"For the cart, I stored the full Product object in each CartItem rather than just productId. Trade-off: slightly more memory, but zero extra API calls when rendering cart. For a production app with large catalogs, I'd store `{ productId, quantity }` and use RTK Query to cache product details."*

---

## 9. React Router

### Setup

**File:** `frontend/pearl-shop-web/src/App.tsx`

```typescript
<BrowserRouter>
  <Routes>
    <Route path="/" element={<ProductListPage />} />
    <Route path="/cart" element={withSuspense(CartPage)} />
    <Route path="/login" element={withSuspense(LoginPage)} />
    <Route path="/orders" element={
      <ProtectedRoute>{withSuspense(OrdersPage)}</ProtectedRoute>
    } />
  </Routes>
</BrowserRouter>
```

### Navigation Methods

| Method | Use Case | File |
|--------|----------|------|
| `<NavLink to="/cart">` | Nav bar links with active styling | `Header.tsx` |
| `<Link to="/">` | Inline text links | `LoginPage.tsx` |
| `useNavigate()` | Programmatic redirect after action | `CartPage.tsx`, `LoginPage.tsx` |
| `<Navigate to="/login">` | Conditional redirect | `ProtectedRoute.tsx` |

### Protected Routes

**File:** `frontend/pearl-shop-web/src/components/ProtectedRoute.tsx`

```typescript
export function ProtectedRoute({ children }) {
  const { user } = useAppSelector(state => state.auth);
  if (!user) return <Navigate to="/login" replace />;
  return <>{children}</>;
}
```

**Interview answer:** *"Protected routes check auth state from Redux. Unauthenticated users get redirected with `replace` so they can't back-navigate into protected pages."*

---

## 10. Lazy Loading

### What It Is

**Code splitting** — load component JavaScript only when the route is visited.

### Where in Our Code

**File:** `frontend/pearl-shop-web/src/pages/lazyPages.tsx`

```typescript
export const CartPage = lazy(() =>
  import('./CartPage').then(m => ({ default: m.CartPage }))
);
```

Wrapped in Suspense:

```typescript
<Suspense fallback={<LazyPageFallback />}>
  <CartPage />
</Suspense>
```

### Impact

- Initial bundle: ProductList + Header + Redux (fast first paint)
- Cart/Orders/Login: loaded on demand (~separate chunk)

**Interview answer:** *"I lazy-load route-level pages, not individual components. Splitting too aggressively increases HTTP requests; route-level is the sweet spot."*

---

## 11. Error Boundaries

### What They Catch vs Don't Catch

| Caught ✅ | NOT Caught ❌ |
|-----------|---------------|
| Render errors | Async errors (fetch) |
| Lifecycle errors | Event handler errors |
| Constructor errors | Errors in error boundary itself |

For async/event errors → try/catch in the handler.

### Where in Our Code

**File:** `frontend/pearl-shop-web/src/components/ErrorBoundary.tsx`

Class component (required — no hook equivalent yet):

```typescript
static getDerivedStateFromError(error) {
  return { hasError: true, error };
}

componentDidCatch(error, info) {
  console.error('ErrorBoundary caught:', error, info.componentStack);
  // Production: send to Sentry/Datadog
}
```

Wraps entire app in `App.tsx`.

---

## 12. TypeScript Patterns

**File:** `frontend/pearl-shop-web/src/types/index.ts`

### Interface vs Type

```typescript
export interface Product { ... }     // Extendable, for object shapes
export type LoadingState = 'idle' | 'loading' | 'succeeded' | 'failed';  // Unions
```

### Typed Redux

```typescript
export type RootState = ReturnType<typeof store.getState>;
export type AppDispatch = typeof store.dispatch;
```

### Generic API Handler

**File:** `frontend/pearl-shop-web/src/services/api.ts`

```typescript
async function handleResponse<T>(response: Response): Promise<T> {
  if (!response.ok) throw new Error(...);
  return response.json();
}
```

### Props Typing

```typescript
interface ProductCardProps {
  product: Product;
  onAddToCart: (product: Product) => void;
}
```

---

## Quick Revision Checklist

- [ ] Explain useState vs Redux — open `ProductListPage.tsx` + `cartSlice.ts`
- [ ] Explain useEffect deps + cleanup — open `ProductListPage.tsx` line 34
- [ ] Explain useMemo — open `ProductListPage.tsx` line 56
- [ ] Explain useCallback + React.memo together — open `ProductCard.tsx`
- [ ] Walk through Redux flow: dispatch → reducer → selector
- [ ] Explain protected routes — open `ProtectedRoute.tsx`
- [ ] Explain lazy loading — open `lazyPages.tsx`
