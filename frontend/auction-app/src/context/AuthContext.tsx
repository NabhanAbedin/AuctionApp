import { createContext, useContext, useState, useEffect, type ReactNode } from 'react';
import { decodeToken, isTokenExpired } from '../utils/tokenUtils';

interface AuthUser {
  userId: string;
  username: string;
  token: string;
}

interface AuthContextValue {
  user: AuthUser | null;
  login: (token: string) => void;
  logout: () => void;
}

const AuthContext = createContext<AuthContextValue | null>(null);

const STORAGE_KEY = 'auction_token';

export function AuthProvider({ children }: { children: ReactNode }) {
  const [user, setUser] = useState<AuthUser | null>(null);

  useEffect(() => {
    const stored = localStorage.getItem(STORAGE_KEY);
    if (stored && !isTokenExpired(stored)) {
      const decoded = decodeToken(stored);
      if (decoded) setUser({ ...decoded, token: stored });
    } else {
      localStorage.removeItem(STORAGE_KEY);
    }
  }, []);

  function login(token: string) {
    const decoded = decodeToken(token);
    if (!decoded) return;
    localStorage.setItem(STORAGE_KEY, token);
    setUser({ ...decoded, token });
  }

  function logout() {
    localStorage.removeItem(STORAGE_KEY);
    setUser(null);
  }

  return <AuthContext.Provider value={{ user, login, logout }}>{children}</AuthContext.Provider>;
}

export function useAuth(): AuthContextValue {
  const ctx = useContext(AuthContext);
  if (!ctx) throw new Error('useAuth must be used inside AuthProvider');
  return ctx;
}
