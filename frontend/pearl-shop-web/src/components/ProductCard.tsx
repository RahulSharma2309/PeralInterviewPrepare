/**
 * REACT.MEMO — prevents re-render when props haven't changed (shallow compare).
 * Interview: "Memoize leaf components that receive stable props but sit under frequently updating parents."
 *
 * WITHOUT memo: re-renders every time ProductList parent re-renders (e.g. search input changes).
 * WITH memo: only re-renders when product or onAddToCart reference changes.
 *
 * See docs/01-react.md § "React.memo and useMemo"
 */
import { memo, useCallback } from 'react';
import type { Product } from '../types';

interface ProductCardProps {
  product: Product;
  onAddToCart: (product: Product) => void;
}

function ProductCardComponent({ product, onAddToCart }: ProductCardProps) {
  const handleClick = useCallback(() => {
    onAddToCart(product);
  }, [onAddToCart, product]);

  return (
    <article className="product-card">
      <h3>{product.name}</h3>
      <p className="category">{product.categoryName}</p>
      <p className="description">{product.description}</p>
      <div className="product-footer">
        <span className="price">${product.price.toFixed(2)}</span>
        <span className="stock">{product.stockQuantity} in stock</span>
        <button onClick={handleClick} disabled={product.stockQuantity === 0}>
          Add to Cart
        </button>
      </div>
    </article>
  );
}

export const ProductCard = memo(ProductCardComponent);
