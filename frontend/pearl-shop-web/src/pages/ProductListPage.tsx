/**
 * PRODUCT LIST PAGE — demonstrates:
 * - useState (local UI state: search, loading, error)
 * - useEffect (side effect: fetch products on mount / when search changes)
 * - useMemo (expensive filtering memoization)
 * - useCallback (stable function reference for memoized children)
 * - Fragment <> (no extra DOM node)
 *
 * See docs/01-react.md for each hook explained with line references.
 */
import { useState, useEffect, useMemo, useCallback, Fragment } from 'react';
import { useAppDispatch } from '../store/hooks';
import { addToCart } from '../store/cartSlice';
import { api } from '../services/api';
import { ProductCard } from '../components/ProductCard';
import type { Product } from '../types';

export function ProductListPage() {
  // useState: LOCAL component state — doesn't need to be in Redux
  const [products, setProducts] = useState<Product[]>([]);
  const [search, setSearch] = useState('');
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  const dispatch = useAppDispatch();

  // useEffect: SIDE EFFECT — runs after render when dependencies change
  // Empty deps [] = run once on mount (componentDidMount equivalent)
  // [search] = re-fetch when search changes (debounce in production!)
  useEffect(() => {
    let cancelled = false;

    async function fetchProducts() {
      setLoading(true);
      setError(null);
      try {
        const data = await api.products.getAll(search || undefined);
        if (!cancelled) setProducts(data);
      } catch (err) {
        if (!cancelled) setError(err instanceof Error ? err.message : 'Failed to load products');
      } finally {
        if (!cancelled) setLoading(false);
      }
    }

    fetchProducts();

    // CLEANUP: prevents state update on unmounted component (memory leak prevention)
    return () => { cancelled = true; };
  }, [search]);

  // useMemo: only recompute filtered list when products or search changes
  // Without useMemo: filter runs on EVERY render (including unrelated parent re-renders)
  const filteredProducts = useMemo(() => {
    if (!search.trim()) return products;
    const term = search.toLowerCase();
    return products.filter(
      p => p.name.toLowerCase().includes(term) || p.description.toLowerCase().includes(term)
    );
  }, [products, search]);

  // useCallback: stable reference so React.memo(ProductCard) actually works
  const handleAddToCart = useCallback((product: Product) => {
    dispatch(addToCart({ product }));
  }, [dispatch]);

  if (loading) return <div className="loading">Loading products...</div>;
  if (error) return <div className="error">Error: {error}</div>;

  // FRAGMENT <> — groups elements without adding a DOM node (vs <div wrapper>)
  return (
    <Fragment>
      <header className="page-header">
        <h1>Products</h1>
        <input
          type="search"
          placeholder="Search products..."
          value={search}
          onChange={(e) => setSearch(e.target.value)}
          aria-label="Search products"
        />
      </header>

      <div className="product-grid">
        {filteredProducts.map(product => (
          <ProductCard
            key={product.id}
            product={product}
            onAddToCart={handleAddToCart}
          />
        ))}
      </div>

      {filteredProducts.length === 0 && (
        <p className="empty-state">No products found.</p>
      )}
    </Fragment>
  );
}
