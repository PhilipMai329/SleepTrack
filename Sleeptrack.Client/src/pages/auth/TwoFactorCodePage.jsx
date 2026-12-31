// Code de la double authentification.
import { useState } from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router';
import { useAuth } from '../../auth/AuthContext.jsx';
import { useTexts } from '../../i18n/TextsContext.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import { AuthShell } from './AuthParts.jsx';

export default function TwoFactorCodePage() {
  const { t } = useTexts();
  const { verifyTwoFactor } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const challenge = location.state;
  const [recovery, setRecovery] = useState(false);
  const [code, setCode] = useState('');
  const [rememberDevice, setRememberDevice] = useState(false);
  const [error, setError] = useState(null);
  const [pending, setPending] = useState(false);

  if (!challenge?.twoFactorToken) return <Navigate to="/connexion" replace />;

  function switchMode(useRecovery) {
    setRecovery(useRecovery);
    setCode('');
    setError(null);
  }

  async function onSubmit(event) {
    event.preventDefault();
    const value = code.trim();
    if (!value) {
      setError({ field: t(recovery ? 'TwoFactor_Recovery_Required' : 'TwoFactor_Code_Required') });
      return;
    }

    setPending(true);
    setError(null);
    try {
      await verifyTwoFactor({
        email: challenge.email,
        twoFactorToken: challenge.twoFactorToken,
        code: recovery ? null : value,
        recoveryCode: recovery ? value : null,
        rememberDevice: !recovery && rememberDevice,
        remember: challenge.remember
      });
      navigate(challenge.from ?? '/tableau-de-bord', { replace: true });
    } catch (failure) {
      setPending(false);
      setCode('');
      if (failure.body?.expired) {
        navigate('/connexion', { replace: true, state: { email: challenge.email, from: challenge.from } });
        return;
      }
      if (failure.body?.lockedUntil) {
        navigate('/connexion', { replace: true, state: { email: challenge.email, from: challenge.from } });
        return;
      }
      setError({ alert: failure.status === 0 ? t('Login_Error_Network') : t(recovery ? 'TwoFactor_Recovery_Wrong' : 'TwoFactor_Code_Wrong') });
    }
  }

  return (
    <AuthShell labelledBy="tf-title">
      <h1 id="tf-title" className="ap-h1">
        {t('TwoFactor_Code_Title')}
      </h1>
      <p className="ap-sub auth-sub">{t(recovery ? 'TwoFactor_Recovery_Intro' : 'TwoFactor_Code_Intro')}</p>
      {error?.alert && (
        <StatusAlert kind="err" style={{ marginTop: 24 }}>
          <p style={{ fontWeight: 600 }}>{error.alert}</p>
          {!recovery && <p>{t('TwoFactor_Code_Wrong_Help')}</p>}
        </StatusAlert>
      )}
      <form className="ap-form auth-form" noValidate onSubmit={onSubmit}>
        {recovery ? (
          <div className="ap-field">
            <label htmlFor="tf-rec">{t('TwoFactor_Recovery_Label')}</label>
            <input
              id="tf-rec"
              className="ap-input tf-recovery"
              type="text"
              autoComplete="off"
              autoCapitalize="characters"
              spellCheck={false}
              maxLength={20}
              placeholder="XXXX-XXXX"
              value={code}
              onChange={(event) => setCode(event.target.value)}
              aria-invalid={error ? 'true' : undefined}
              aria-describedby={error?.field ? 'tf-rec-err' : undefined}
            />
            {error?.field && (
              <p id="tf-rec-err" className="ap-err">
                {error.field}
              </p>
            )}
          </div>
        ) : (
          <>
            <div className="ap-field">
              <label htmlFor="tf-code">{t('TwoFactor_Code_Label')}</label>
              <input
                id="tf-code"
                className="ap-input tf-otp"
                inputMode="numeric"
                autoComplete="one-time-code"
                maxLength={6}
                placeholder="000000"
                value={code}
                onChange={(event) => setCode(event.target.value.replace(/\D/g, ''))}
                aria-invalid={error ? 'true' : undefined}
                aria-describedby={error?.field ? 'tf-code-err' : undefined}
              />
              {error?.field && (
                <p id="tf-code-err" className="ap-err">
                  {error.field}
                </p>
              )}
            </div>
            <label className="ap-check">
              <input type="checkbox" checked={rememberDevice} onChange={(event) => setRememberDevice(event.target.checked)} />
              {t('TwoFactor_RememberDevice')}
            </label>
          </>
        )}
        <button type="submit" className="ap-btn ap-btn-main ap-btn-block auth-submit" disabled={pending}>
          {t('TwoFactor_Submit')}
        </button>
      </form>
      <hr className="ap-sep tf-sep" />
      {recovery ? (
        <p className="tf-switch">
          <button type="button" className="auth-link-button" onClick={() => switchMode(false)}>
            {t('TwoFactor_UseApp')}
          </button>
        </p>
      ) : (
        <p className="tf-switch">
          {t('TwoFactor_NoAccess')}{' '}
          <button type="button" className="auth-link-button" onClick={() => switchMode(true)}>
            {t('TwoFactor_UseRecovery')}
          </button>
        </p>
      )}
    </AuthShell>
  );
}
