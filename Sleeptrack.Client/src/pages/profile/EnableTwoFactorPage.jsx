// Activation de la double authentification.
import { useEffect, useRef, useState } from 'react';
import { useNavigate } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import LoadError from '../../components/LoadError.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import { errorMessages } from '../../lib/apiErrors.js';
import { BackLink } from '../auth/AuthParts.jsx';

function CopyIcon() {
  return (
    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect x="9" y="9" width="12" height="12" rx="2" />
      <path d="M5 15V5a2 2 0 0 1 2-2h10" />
    </svg>
  );
}

export { CopyIcon };

export default function EnableTwoFactorPage() {
  const { t } = useTexts();
  const navigate = useNavigate();
  const [setup, setSetup] = useState(null);
  const [qr, setQr] = useState(null);
  const [loadFailed, setLoadFailed] = useState(false);
  const [attempt, setAttempt] = useState(0);
  const [code, setCode] = useState('');
  const [error, setError] = useState(null);
  const [pending, setPending] = useState(false);
  const [copied, setCopied] = useState(false);
  const setupRequest = useRef(null);

  useEffect(() => {
    let cancelled = false;
    setLoadFailed(false);
    if (setupRequest.current?.attempt !== attempt) {
      setupRequest.current = { attempt, promise: apiFetch('/api/users/me/2fa/setup', { method: 'POST' }) };
    }
    setupRequest.current.promise
      .then(async (response) => {
        if (cancelled) return;
        setSetup(response);
        const { default: QRCode } = await import('qrcode');
        const image = await QRCode.toDataURL(response.authenticatorUri, {
          margin: 0,
          width: 320,
          color: { dark: '#2B2440', light: '#FFFFFF' }
        });
        if (!cancelled) setQr(image);
      })
      .catch((failure) => {
        if (cancelled) return;
        if (failure.status === 400) navigate('/profil', { replace: true });
        else setLoadFailed(true);
      });
    return () => {
      cancelled = true;
    };
  }, [attempt, navigate]);

  async function copyKey() {
    try {
      await navigator.clipboard.writeText(setup.sharedKey.replace(/\s/g, ''));
      setCopied(true);
    } catch {
      setCopied(false);
    }
  }

  async function onSubmit(event) {
    event.preventDefault();
    if (code.length !== 6) {
      setError(t('TwoFactor_Code_Required'));
      return;
    }
    setPending(true);
    setError(null);
    try {
      const response = await apiFetch('/api/users/me/2fa/enable', { method: 'POST', body: { code } });
      navigate('/profil/codes-recuperation', { replace: true, state: { codes: response.recoveryCodes, justEnabled: true } });
    } catch (failure) {
      setPending(false);
      setCode('');
      setError(failure.status === 0 ? t('Login_Error_Network') : errorMessages(failure)[0] ?? t('TwoFactor_Code_Wrong'));
    }
  }

  return (
    <div className="ap-main ap-narrow">
      <BackLink to="/profil">{t('TwoFactor_BackToProfile')}</BackLink>
      <h1 className="ap-h1 auth-title-back">{t('TwoFactor_Enable_Title')}</h1>
      <p className="ap-sub">{t('TwoFactor_Enable_Intro')}</p>
      {loadFailed && <LoadError onRetry={() => setAttempt((value) => value + 1)} />}
      {setup && (
        <div className="ap-card tf-card">
          <ol className="tf-steps">
            <li>
              <div>
                <h2 className="ap-h3">{t('TwoFactor_Step1_Title')}</h2>
                <p className="ap-muted tf-step-text">{t('TwoFactor_Step1_Text')}</p>
              </div>
            </li>
            <li>
              <div>
                <h2 className="ap-h3">{t('TwoFactor_Step2_Title')}</h2>
                <div className="tf-qr-row">
                  {qr ? <img className="tf-qr" src={qr} alt={t('TwoFactor_Qr_Alt')} width="184" height="184" /> : <div className="tf-qr" />}
                  <div className="tf-key-box">
                    <p className="ap-muted" style={{ margin: 0 }}>
                      {t('TwoFactor_Step2_Manual')}
                    </p>
                    <p className="tf-key">{setup.sharedKey}</p>
                    <button type="button" className="ap-btn ap-btn-soft ap-btn-sm" style={{ marginTop: 12 }} onClick={copyKey}>
                      <CopyIcon />
                      {t('TwoFactor_CopyKey')}
                    </button>
                    <p className="ap-sr" role="status">
                      {copied ? t('TwoFactor_Copied') : ''}
                    </p>
                  </div>
                </div>
              </div>
            </li>
            <li>
              <div>
                <h2 className="ap-h3">{t('TwoFactor_Step3_Title')}</h2>
                {error && (
                  <StatusAlert kind="err" style={{ marginTop: 16, maxWidth: 360 }}>
                    {error}
                  </StatusAlert>
                )}
                <form className="ap-form tf-enable-form" noValidate onSubmit={onSubmit}>
                  <div className="ap-field">
                    <label htmlFor="ac-code">{t('TwoFactor_Code_Label')}</label>
                    <input
                      id="ac-code"
                      className="ap-input tf-otp"
                      inputMode="numeric"
                      autoComplete="one-time-code"
                      maxLength={6}
                      placeholder="000000"
                      value={code}
                      onChange={(event) => setCode(event.target.value.replace(/\D/g, ''))}
                      aria-invalid={error ? 'true' : undefined}
                    />
                  </div>
                  <div>
                    <button type="submit" className="ap-btn ap-btn-main" disabled={pending}>
                      {t('TwoFactor_Enable_Submit')}
                    </button>
                  </div>
                </form>
              </div>
            </li>
          </ol>
        </div>
      )}
    </div>
  );
}
