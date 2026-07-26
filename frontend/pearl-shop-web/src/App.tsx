/**
 * APP ROOT — React Router v6 setup with lazy-loaded routes.
 * See docs/01-react.md § "Routing & Navigation"
 */
import { BrowserRouter, Routes, Route } from 'react-router-dom';
import { Provider } from 'react-redux';
import { store } from './store/store';
import { ErrorBoundary } from './components/ErrorBoundary';
import { Header } from './components/Header';
import { ProtectedRoute } from './components/ProtectedRoute';
import { ProductListPage } from './pages/ProductListPage';
import { CartPage, OrdersPage, LoginPage, withSuspense } from './pages/lazyPages';
import './App.css';

export default function App() {
  return (
    <Provider store={store}>
      <ErrorBoundary>
        <BrowserRouter>
          <div className="app">
            <Header />
            <main className="main-content">
              <Routes>
                <Route path="/" element={<ProductListPage />} />
                <Route path="/cart" element={withSuspense(CartPage)} />
                <Route path="/login" element={withSuspense(LoginPage)} />
                <Route
                  path="/orders"
                  element={
                    <ProtectedRoute>
                      {withSuspense(OrdersPage)}
                    </ProtectedRoute>
                  }
                />
              </Routes>
            </main>
          </div>
        </BrowserRouter>
      </ErrorBoundary>
    </Provider>
  );
}
