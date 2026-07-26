/**
 * CART PAGE — Redux state consumption pattern.
 * useSelector reads global cart state; no prop drilling from App.
 */
import { useAppSelector, useAppDispatch } from '../store/hooks';
import { removeFromCart, updateQuantity, clearCart } from '../store/cartSlice';
import { useState } from 'react';
import { useNavigate } from 'react-router-dom';
import { api } from '../services/api';

export function CartPage() {
  const { items, totalItems, totalPrice } = useAppSelector(state => state.cart);
  const { user } = useAppSelector(state => state.auth);
  const dispatch = useAppDispatch();
  const navigate = useNavigate();

  const [address, setAddress] = useState('');
  const [checkoutLoading, setCheckoutLoading] = useState(false);
  const [checkoutError, setCheckoutError] = useState<string | null>(null);

  const handleCheckout = async () => {
    if (!user) {
      navigate('/login');
      return;
    }
    if (!address.trim()) {
      setCheckoutError('Please enter a shipping address');
      return;
    }

    setCheckoutLoading(true);
    setCheckoutError(null);
    try {
      await api.orders.place(
        address,
        items.map(i => ({ productId: i.product.id, quantity: i.quantity }))
      );
      dispatch(clearCart());
      navigate('/orders');
    } catch (err) {
      setCheckoutError(err instanceof Error ? err.message : 'Checkout failed');
    } finally {
      setCheckoutLoading(false);
    }
  };

  if (items.length === 0) {
    return (
      <div className="cart-empty">
        <h1>Your Cart</h1>
        <p>Your cart is empty.</p>
      </div>
    );
  }

  return (
    <div className="cart-page">
      <h1>Your Cart ({totalItems} items)</h1>

      <ul className="cart-items">
        {items.map(item => (
          <li key={item.product.id} className="cart-item">
            <span>{item.product.name}</span>
            <input
              type="number"
              min={1}
              max={item.product.stockQuantity}
              value={item.quantity}
              onChange={(e) =>
                dispatch(updateQuantity({
                  productId: item.product.id,
                  quantity: parseInt(e.target.value, 10),
                }))
              }
            />
            <span>${(item.product.price * item.quantity).toFixed(2)}</span>
            <button onClick={() => dispatch(removeFromCart(item.product.id))}>
              Remove
            </button>
          </li>
        ))}
      </ul>

      <div className="cart-summary">
        <strong>Total: ${totalPrice.toFixed(2)}</strong>
        <input
          type="text"
          placeholder="Shipping address"
          value={address}
          onChange={(e) => setAddress(e.target.value)}
        />
        {checkoutError && <p className="error">{checkoutError}</p>}
        <button onClick={handleCheckout} disabled={checkoutLoading}>
          {checkoutLoading ? 'Processing...' : 'Place Order'}
        </button>
      </div>
    </div>
  );
}
