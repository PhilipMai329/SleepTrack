// Utilisateur connecté et jeton.
import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router';
import { apiFetch, getDeviceToken, getToken, setDeviceToken, setToken, setUnauthorizedHandler } from '../api/client.js';

const AuthContext = createContext(null);

export function AuthProvider({ children }) {
  const [user, setUser] = useState(null);
  const [loading, setLoading] = useState(Boolean(getToken()));
  const [expired, setExpired] = useState(false);
  const navigate = useNavigate();

  const logout = useCallback(() => {
    setToken(null);
    setUser(null);
  }, []);

  useEffect(() => {
    setUnauthorizedHandler(() => {
      setUser(null);
      setExpired(true);
      navigate('/connexion', { replace: true });
    });
  }, [navigate]);

  useEffect(() => {
    if (!getToken()) return;
    apiFetch('/api/users/me')
      .then(setUser)
      .catch(() => setToken(null))
      .finally(() => setLoading(false));
  }, []);

  const setSession = useCallback((response, remember) => {
    setToken(response.token, remember);
    setDeviceToken(response.deviceToken);
    setUser(response.user);
    setExpired(false);
  }, []);

  const login = useCallback(
    async (email, password, remember = false) => {
      const response = await apiFetch('/api/auth/login', {
        method: 'POST',
        body: { email, password, deviceToken: getDeviceToken() }
      });
      if (!response.twoFactorRequired) setSession(response, remember);
      return response;
    },
    [setSession]
  );

  const loginWithGoogle = useCallback(
    async (credential, remember = false) => {
      const response = await apiFetch('/api/auth/google', {
        method: 'POST',
        body: { credential, deviceToken: getDeviceToken() }
      });
      if (!response.twoFactorRequired) setSession(response, remember);
      return response;
    },
    [setSession]
  );

  const verifyTwoFactor = useCallback(
    async ({ email, twoFactorToken, code, recoveryCode, rememberDevice, remember }) => {
      const response = await apiFetch('/api/auth/login/2fa', {
        method: 'POST',
        body: { email, twoFactorToken, code, recoveryCode, rememberDevice }
      });
      setSession(response, remember);
      return response;
    },
    [setSession]
  );

  return (
    <AuthContext.Provider value={{ user, loading, expired, login, loginWithGoogle, verifyTwoFactor, logout, setSession, setUser }}>
      {children}
    </AuthContext.Provider>
  );
}

export function useAuth() {
  return useContext(AuthContext);
}

export function RequireAuth({ children }) {
  const { user, loading } = useAuth();
  const location = useLocation();
  if (loading) return null;
  if (!user) return <Navigate to="/connexion" replace state={{ from: location.pathname + location.search }} />;
  if (user.profileIncomplete && location.pathname !== '/profil/completer') return <Navigate to="/profil/completer" replace />;
  return children;
}

export function GuestOnly({ children }) {
  const { user, loading } = useAuth();
  if (loading) return null;
  if (user) return <Navigate to="/tableau-de-bord" replace />;
  return children;
}
