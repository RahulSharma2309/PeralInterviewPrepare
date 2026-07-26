import type { Product, AuthResponse, OrderSummary } from '../types';

const API_BASE = import.meta.env.VITE_API_URL ?? 'http://localhost:5064/api';

function getAuthHeaders(): HeadersInit {
  const token = localStorage.getItem('token');
  return {
    'Content-Type': 'application/json',
    ...(token ? { Authorization: `Bearer ${token}` } : {}),
  };
}

async function handleResponse<T>(response: Response): Promise<T> {
  if (!response.ok) {
    const error = await response.json().catch(() => ({ message: response.statusText }));
    throw new Error(error.message ?? 'Request failed');
  }
  return response.json();
}

export const api = {
  products: {
    getAll: (search?: string, categoryId?: number): Promise<Product[]> => {
      const params = new URLSearchParams();
      if (search) params.set('search', search);
      if (categoryId) params.set('categoryId', String(categoryId));
      const qs = params.toString();
      return fetch(`${API_BASE}/products${qs ? `?${qs}` : ''}`)
        .then(r => handleResponse<Product[]>(r));
    },
    getById: (id: number): Promise<Product> =>
      fetch(`${API_BASE}/products/${id}`).then(r => handleResponse<Product>(r)),
  },
  auth: {
    login: (email: string, password: string): Promise<AuthResponse> =>
      fetch(`${API_BASE}/auth/login`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email, password }),
      }).then(r => handleResponse<AuthResponse>(r)),
    register: (email: string, password: string, fullName: string): Promise<AuthResponse> =>
      fetch(`${API_BASE}/auth/register`, {
        method: 'POST',
        headers: { 'Content-Type': 'application/json' },
        body: JSON.stringify({ email, password, fullName }),
      }).then(r => handleResponse<AuthResponse>(r)),
  },
  orders: {
    place: (shippingAddress: string, items: { productId: number; quantity: number }[]) =>
      fetch(`${API_BASE}/orders`, {
        method: 'POST',
        headers: getAuthHeaders(),
        body: JSON.stringify({ shippingAddress, items }),
      }).then(r => handleResponse(r)),
    getMyOrders: (): Promise<OrderSummary[]> =>
      fetch(`${API_BASE}/orders/my`, { headers: getAuthHeaders() })
        .then(r => handleResponse<OrderSummary[]>(r)),
  },
};
