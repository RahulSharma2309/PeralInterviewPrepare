/**
 * AUTH SLICE — demonstrates async thunk pattern with createAsyncThunk.
 * See docs/01-react.md § "Redux Async Thunks" and docs/05-auth.md
 */
import { createSlice, createAsyncThunk, type PayloadAction } from '@reduxjs/toolkit';
import { api } from '../services/api';
import type { User, LoadingState } from '../types';

interface AuthState {
  user: User | null;
  status: LoadingState;
  error: string | null;
}

const initialState: AuthState = {
  user: loadUserFromStorage(),
  status: 'idle',
  error: null,
};

function loadUserFromStorage(): User | null {
  const token = localStorage.getItem('token');
  const email = localStorage.getItem('email');
  const fullName = localStorage.getItem('fullName');
  const role = localStorage.getItem('role');
  if (token && email && fullName && role) {
    return { token, email, fullName, role };
  }
  return null;
}

export const loginUser = createAsyncThunk(
  'auth/login',
  async ({ email, password }: { email: string; password: string }, { rejectWithValue }) => {
    try {
      const response = await api.auth.login(email, password);
      localStorage.setItem('token', response.token);
      localStorage.setItem('email', response.email);
      localStorage.setItem('fullName', response.fullName);
      localStorage.setItem('role', response.role);
      return response;
    } catch (err) {
      return rejectWithValue(err instanceof Error ? err.message : 'Login failed');
    }
  }
);

export const registerUser = createAsyncThunk(
  'auth/register',
  async ({ email, password, fullName }: { email: string; password: string; fullName: string }, { rejectWithValue }) => {
    try {
      const response = await api.auth.register(email, password, fullName);
      localStorage.setItem('token', response.token);
      localStorage.setItem('email', response.email);
      localStorage.setItem('fullName', response.fullName);
      localStorage.setItem('role', response.role);
      return response;
    } catch (err) {
      return rejectWithValue(err instanceof Error ? err.message : 'Registration failed');
    }
  }
);

const authSlice = createSlice({
  name: 'auth',
  initialState,
  reducers: {
    logout: (state) => {
      state.user = null;
      localStorage.removeItem('token');
      localStorage.removeItem('email');
      localStorage.removeItem('fullName');
      localStorage.removeItem('role');
    },
  },
  extraReducers: (builder) => {
    builder
      .addCase(loginUser.pending, (state) => {
        state.status = 'loading';
        state.error = null;
      })
      .addCase(loginUser.fulfilled, (state, action: PayloadAction<{ token: string; email: string; fullName: string; role: string }>) => {
        state.status = 'succeeded';
        state.user = action.payload;
      })
      .addCase(loginUser.rejected, (state, action) => {
        state.status = 'failed';
        state.error = action.payload as string;
      })
      .addCase(registerUser.pending, (state) => {
        state.status = 'loading';
        state.error = null;
      })
      .addCase(registerUser.fulfilled, (state, action) => {
        state.status = 'succeeded';
        state.user = action.payload;
      })
      .addCase(registerUser.rejected, (state, action) => {
        state.status = 'failed';
        state.error = action.payload as string;
      });
  },
});

export const { logout } = authSlice.actions;
export default authSlice.reducer;
