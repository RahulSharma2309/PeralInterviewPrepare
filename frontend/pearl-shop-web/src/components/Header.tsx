/**
 * HEADER — React Router NavLink + Redux selectors.
 * Protected route pattern demonstrated in App.tsx.
 */
import { NavLink } from 'react-router-dom';
import { useAppSelector, useAppDispatch } from '../store/hooks';
import { logout } from '../store/authSlice';

export function Header() {
  const { totalItems } = useAppSelector(state => state.cart);
  const { user } = useAppSelector(state => state.auth);
  const dispatch = useAppDispatch();

  return (
    <header className="app-header">
      <NavLink to="/" className="logo">Pearl Shop</NavLink>
      <nav>
        <NavLink to="/" end>Products</NavLink>
        <NavLink to="/cart">Cart ({totalItems})</NavLink>
        {user ? (
          <>
            <NavLink to="/orders">Orders</NavLink>
            <span className="user-greeting">Hi, {user.fullName}</span>
            <button onClick={() => dispatch(logout())}>Logout</button>
          </>
        ) : (
          <NavLink to="/login">Login</NavLink>
        )}
      </nav>
    </header>
  );
}
