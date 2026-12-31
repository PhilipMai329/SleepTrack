// Page de connexion.
import { useEffect, useState } from 'react';
import { Link, Navigate, useLocation, useNavigate } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { useTexts } from '../i18n/TextsContext.jsx';
import { clock } from '../format.js';
import { AuthShell, PasswordInput, emailError } from './auth/AuthParts.jsx';
import GoogleSignInButton from '../components/GoogleSignInButton.jsx';

function LockIcon() {
  return (
    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect x="5" y="11" width="14" height="9" rx="2" />
      <path d="M8 11V8a4 4 0 0 1 8 0v3" />
    </svg>
  );
}

function AlertIcon() {
  return (
    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <circle cx="12" cy="12" r="9" />
      <path d="M12 7.5v5.5M12 16.5h.01" />
    </svg>
  );
}

export default function LoginPage() {
  const { t } = useTexts();
  const { user, login, expired } = useAuth();
  const navigate = useNavigate();
  const location = useLocation();
  const [email, setEmail] = useState(location.state?.email ?? '');
  const [password, setPassword] = useState('');
  const [remember, setRemember] = useState(false);
  const [pending, setPending] = useState(false);
  const [done, setDone] = useState(false);
  const [failure, setFailure] = useState(null);
  const [lockedUntil, setLockedUntil] = useState(null);
  const [fieldErrors, setFieldErrors] = useState({});

  const destination = location.state?.from ?? '/tableau-de-bord';

  useEffect(() => {
    if (!lockedUntil) return undefined;
    const timer = setTimeout(() => setLockedUntil(null), Math.max(0, lockedUntil - Date.now()));
    return () => clearTimeout(timer);
  }, [lockedUntil]);

  if (user && !pending && !done) return <Navigate to={destination} replace />;

  const locked = lockedUntil != null;
  const unlockAt = locked ? clock(lockedUntil.getHours() + lockedUntil.getMinutes() / 60, t) : '';

  async function onSubmit(event) {
    event.preventDefault();
    const errors = {
      email: emailError(email, t),
      password: password ? null : t('Account_Password_Required')
    };
    setFieldErrors(errors);
    if (errors.email || errors.password) return;

    setPending(true);
    setFailure(null);
    try {
      const response = await login(email.trim(), password, remember);
      if (response.twoFactorRequired) {
        navigate('/connexion/code', {
          replace: true,
          state: { email: email.trim(), twoFactorToken: response.twoFactorToken, remember, from: destination }
        });
        return;
      }
      setDone(true);
      navigate(destination, { replace: true });
    } catch (error) {
      setPassword('');
      setPending(false);
      const until = error.body?.lockedUntil;
      if (until) {
        setLockedUntil(new Date(until));
        return;
      }
      setFailure(error.status === 0 ? { network: true } : { remaining: error.body?.remainingAttempts ?? null });
    }
  }

  let hint = t('Login_Error_Retry');
  if (failure?.remaining != null && failure.remaining <= 2) {
    hint = failure.remaining === 1 ? t('Login_Error_RemainingOne') : t('Login_Error_Remaining', failure.remaining);
  }

  let submitLabel = t('Login_Submit');
  if (locked) submitLabel = t('Login_Blocked_Submit', unlockAt);
  else if (pending) submitLabel = t('Login_Pending');

  return (
    <AuthShell labelledBy="login-title">
      <h1 id="login-title" className="ap-h1 auth-title">
        {t('Login_Title')}
      </h1>
      {expired && !failure && !locked && (
        <div className="ap-alert ap-alert-info auth-alert" role="status">
          <p>{t('Login_Expired')}</p>
        </div>
      )}
      {failure && !locked && !pending && (
        <div className="ap-alert ap-alert-err auth-alert" role="alert">
          <AlertIcon />
          <div>
            {failure.network ? (
              <p style={{ fontWeight: 600 }}>{t('Login_Error_Network')}</p>
            ) : (
              <>
                <p style={{ fontWeight: 600 }}>{t('Login_Error_Wrong')}</p>
                <p style={{ marginTop: 2 }}>{hint}</p>
              </>
            )}
          </div>
        </div>
      )}
      {locked && (
        <div className="ap-alert ap-alert-info auth-alert" role="alert">
          <LockIcon />
          <div>
            <p style={{ fontWeight: 600 }}>{t('Login_Blocked_Title', unlockAt)}</p>
            <p style={{ marginTop: 2 }}>{t('Login_Blocked_Body')}</p>
            <Link className="ap-link" to="/mot-de-passe-oublie" state={{ email: email.trim() }}>
              {t('Login_Blocked_Reset')}
            </Link>
          </div>
        </div>
      )}
      <form className="ap-form auth-login-form" noValidate onSubmit={onSubmit}>
        <div className="ap-field">
          <label htmlFor="login-email">{t('Login_Email')}</label>
          <input
            id="login-email"
            className="ap-input"
            type="email"
            autoComplete="username"
            inputMode="email"
            maxLength={254}
            placeholder={t('Login_EmailPlaceholder')}
            value={email}
            disabled={locked}
            onChange={(event) => {
              setEmail(event.target.value);
              setFieldErrors({ ...fieldErrors, email: null });
            }}
            aria-invalid={fieldErrors.email ? 'true' : undefined}
            aria-describedby={fieldErrors.email ? 'login-email-err' : undefined}
          />
          {fieldErrors.email && (
            <p id="login-email-err" className="ap-err">
              {fieldErrors.email}
            </p>
          )}
        </div>
        <div className="ap-field">
          <div className="auth-label-row">
            <label htmlFor="login-password">{t('Login_Password')}</label>
            <Link className="auth-forgot" to="/mot-de-passe-oublie" state={{ email: email.trim() }}>
              {t('Login_Forgot')}
            </Link>
          </div>
          <PasswordInput
            id="login-password"
            value={password}
            autoComplete="current-password"
            disabled={locked}
            onChange={(value) => {
              setPassword(value);
              setFieldErrors({ ...fieldErrors, password: null });
            }}
            invalid={Boolean(fieldErrors.password)}
            describedBy={fieldErrors.password ? 'login-password-err' : undefined}
          />
          {fieldErrors.password && (
            <p id="login-password-err" className="ap-err">
              {fieldErrors.password}
            </p>
          )}
        </div>
        <div className="auth-row auth-remember">
          <label className="ap-check">
            <input type="checkbox" checked={remember} disabled={locked} onChange={(event) => setRemember(event.target.checked)} />
            {t('Login_Remember')}
          </label>
          <Link className="ap-link" to="/inscription">
            {t('Login_CreateAccount')}
          </Link>
        </div>
        <button className="ap-btn ap-btn-main ap-btn-block auth-submit" type="submit" disabled={locked || pending || done}>
          {pending && (
            <svg className="auth-spin" width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2.4" strokeLinecap="round" aria-hidden="true">
              <path d="M21 12a9 9 0 1 1-9-9" />
            </svg>
          )}
          {submitLabel}
        </button>
        <p className="auth-status" role="status">
          {done ? t('Login_Success') : ''}
        </p>
      </form>
      {!locked && <GoogleSignInButton text="signin_with" remember={remember} from={destination} />}
    </AuthShell>
  );
}
