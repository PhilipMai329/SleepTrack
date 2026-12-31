// Bouton de connexion avec Google.
import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { apiFetch } from '../api/client.js';
import { useAuth } from '../auth/AuthContext.jsx';
import { useTexts } from '../i18n/TextsContext.jsx';
import { loadGoogleIdentity } from '../lib/googleIdentity.js';
import { currentTheme } from '../theme.js';

export default function GoogleSignInButton({ text = 'continue_with', remember = false, from = '/tableau-de-bord' }) {
  const { t, language } = useTexts();
  const { loginWithGoogle } = useAuth();
  const navigate = useNavigate();
  const container = useRef(null);
  const [clientId, setClientId] = useState(null);
  const [error, setError] = useState(null);
  const [pending, setPending] = useState(false);
  const [theme, setTheme] = useState(currentTheme);
  const latest = useRef({ remember, from });
  latest.current = { remember, from };

  useEffect(() => {
    let cancelled = false;
    apiFetch('/api/auth/google/config')
      .then((config) => !cancelled && config.enabled && setClientId(config.clientId))
      .catch(() => {});
    return () => {
      cancelled = true;
    };
  }, []);

  useEffect(() => {
    const update = () => setTheme(currentTheme());
    const observer = new MutationObserver(update);
    observer.observe(document.documentElement, { attributes: true, attributeFilter: ['data-theme'] });
    const system = window.matchMedia?.('(prefers-color-scheme: dark)');
    system?.addEventListener?.('change', update);
    return () => {
      observer.disconnect();
      system?.removeEventListener?.('change', update);
    };
  }, []);

  useEffect(() => {
    if (!clientId) return undefined;
    let cancelled = false;

    async function onCredential({ credential }) {
      const { remember: keep, from: destination } = latest.current;
      setPending(true);
      setError(null);
      try {
        const response = await loginWithGoogle(credential, keep);
        if (response.twoFactorRequired) {
          navigate('/connexion/code', {
            replace: true,
            state: { email: response.user?.email, twoFactorToken: response.twoFactorToken, remember: keep, from: destination }
          });
          return;
        }
        navigate(destination, { replace: true });
      } catch (failure) {
        setPending(false);
        setError(failure.status === 0 ? t('Login_Error_Network') : failure.title || t('Login_Google_Error'));
      }
    }

    loadGoogleIdentity()
      .then((google) => {
        if (cancelled || !container.current) return;
        google.accounts.id.initialize({ client_id: clientId, callback: onCredential });
        container.current.replaceChildren();
        google.accounts.id.renderButton(container.current, {
          type: 'standard',
          theme: theme === 'dark' ? 'filled_black' : 'outline',
          size: 'large',
          shape: 'pill',
          text,
          width: Math.min(400, container.current.clientWidth || 320),
          locale: language
        });
      })
      .catch(() => !cancelled && setError(t('Login_Google_Error')));
    return () => {
      cancelled = true;
    };
  }, [clientId, language, theme, text, loginWithGoogle, navigate, t]);

  if (!clientId) return null;

  return (
    <div className="google-signin" aria-busy={pending ? 'true' : undefined}>
      <p className="google-signin-or">
        <span>{t('Login_Or')}</span>
      </p>
      <div ref={container} className="google-signin-button" data-testid="google-signin-button" />
      {error && (
        <p className="ap-err google-signin-error" role="alert">
          {error}
        </p>
      )}
    </div>
  );
}
