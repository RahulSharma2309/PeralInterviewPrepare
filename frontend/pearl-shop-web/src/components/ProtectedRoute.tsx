/**
 * PROTECTED ROUTE — redirects unauthenticated users.
 * See docs/05-auth.md § "Frontend Route Guards"
 */
import { Navigate } from 'react-router-dom';
import { useAppSelector } from '../store/hooks';

interface ProtectedRouteProps {
  children: React.ReactNode;
}

export function ProtectedRoute({ children }: ProtectedRouteProps) {
  const { user } = useAppSelector(state => state.auth);
  if (!user) return <Navigate to="/login" replace />;
  return <>{children}</>;
}
