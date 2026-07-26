/**
 * LAZY LOADING — code splitting via React.lazy + Suspense.
 * CartPage bundle is NOT loaded until user navigates to /cart.
 * Interview: "Reduces initial bundle size; improves Time to Interactive."
 *
 * See docs/01-react.md § "Lazy Loading & Code Splitting"
 */
import { lazy, Suspense } from 'react';

export const CartPage = lazy(() =>
  import('./CartPage').then(m => ({ default: m.CartPage }))
);

export const OrdersPage = lazy(() =>
  import('./OrdersPage').then(m => ({ default: m.OrdersPage }))
);

export const LoginPage = lazy(() =>
  import('./LoginPage').then(m => ({ default: m.LoginPage }))
);

export function LazyPageFallback() {
  return <div className="loading">Loading page...</div>;
}

export function withSuspense(Component: React.ComponentType) {
  return (
    <Suspense fallback={<LazyPageFallback />}>
      <Component />
    </Suspense>
  );
}
