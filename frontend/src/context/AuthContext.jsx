import React, { createContext, useContext, useEffect, useState } from 'react';
import { api } from '../api/client.js';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(() => {
    const raw = localStorage.getItem('bmt_user');
    return raw ? JSON.parse(raw) : null;
  });

  useEffect(() => {
    const handleUnauthorized = () => setUser(null);
    window.addEventListener('auth:unauthorized', handleUnauthorized);
    return () => window.removeEventListener('auth:unauthorized', handleUnauthorized);
  }, []);

  const saveSession = (authResponse) => {
    localStorage.setItem('bmt_token', authResponse.token);
    localStorage.setItem('bmt_user', JSON.stringify(authResponse.user));
    setUser(authResponse.user);
  };

  const login = async (email, password) => {
    const data = await api.login({ email, password });
    saveSession(data);
    return data.user;
  };

  const register = async (payload) => {
    const data = await api.register(payload);
    saveSession(data);
    return data.user;
  };

  const logout = async () => {
    try {
      if (localStorage.getItem('bmt_token')) {
        await api.logout();
      }
    } catch {
      // Ignore logout network errors on expired tokens
    } finally {
      localStorage.removeItem('bmt_token');
      localStorage.removeItem('bmt_user');
      setUser(null);
    }
  };

  const hasRole = (role) => Boolean(user?.roles?.includes(role));

  return (
    <AuthContext.Provider value={{ user, login, register, logout, hasRole }}>
      {children}
    </AuthContext.Provider>
  );
}

export const useAuth = () => useContext(AuthContext);
