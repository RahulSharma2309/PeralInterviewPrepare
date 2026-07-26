/**
 * SHARED TYPES — TypeScript typing patterns for interview prep.
 * See docs/01-react.md § "TypeScript Patterns"
 */

export interface Product {
  id: number;
  name: string;
  description: string;
  price: number;
  stockQuantity: number;
  categoryName: string;
  isActive: boolean;
}

export interface CartItem {
  product: Product;
  quantity: number;
}

export interface User {
  email: string;
  fullName: string;
  role: string;
  token: string;
}

export interface AuthResponse {
  token: string;
  email: string;
  fullName: string;
  role: string;
}

export interface OrderSummary {
  id: number;
  totalAmount: number;
  status: string;
  createdAt: string;
  itemCount: number;
}

export interface ApiError {
  message: string;
  traceId?: string;
}

export type LoadingState = 'idle' | 'loading' | 'succeeded' | 'failed';
