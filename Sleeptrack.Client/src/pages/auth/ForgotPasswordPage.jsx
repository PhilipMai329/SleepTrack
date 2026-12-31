// Page Mot de passe oublié.
import { useState } from 'react';
import { Link, useLocation } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import { AuthShell, BackLink, emailError } from './AuthParts.jsx';

export default function ForgotPasswordPage() {
  const { t } = useTexts();
  const location = useLocation();
  const [email, setEmail] = useState(location.state?.email ?? '');
  const [error, setError] = useState(null);
  const [sentTo, setSentTo] = useState(null);
  const [pending, setPending] = useState(false);
  const [failure, setFailure] = useState(null);

  async function send(address) {
    setPending(true);
    setFailure(null);
    try {
      await apiFetch('/api/auth/forgot-password', { method: 'POST', body: { email: address } });
      setSentTo(address);
    } catch (problem) {
      setFailure(problem.status === 0 ? t('Login_Error_Network') : t('ForgotPassword_Error'));
    } finally {
      setPending(false);
    }
  }

  function onSubmit(event) {
    event.preventDefault();
    const problem = emailError(email, t);
    setError(problem);
    if (!problem) send(email.trim());
  }

  return (
    <AuthShell labelledBy="forgot-title">
      <BackLink to="/connexion">{t('ForgotPassword_BackToLogin')}</BackLink>
      <h1 id="forgot-title" className="ap-h1 auth-title-back">
        {t('ForgotPassword_Heading')}
      </h1>
      {failure && (
        <StatusAlert kind="err" style={{ marginTop: 24 }}>
          {failure}
        </StatusAlert>
      )}
      {sentTo ? (
        <>
          <StatusAlert kind="ok" style={{ marginTop: 24 }}>
            <p style={{ fontWeight: 600 }}>{t('ForgotPassword_SentTo', sentTo)}</p>
            <p>{t('ForgotPassword_SentHelp')}</p>
          </StatusAlert>
          <div className="ap-row" style={{ marginTop: 24 }}>
            <Link to="/connexion" className="ap-btn ap-btn-main" state={{ email: sentTo }}>
              {t('ForgotPassword_BackToLogin')}
            </Link>
            <button type="button" className="ap-link auth-link-button" disabled={pending} onClick={() => send(sentTo)}>
              {t('ForgotPassword_Resend')}
            </button>
          </div>
        </>
      ) : (
        <>
          <p className="ap-sub auth-sub">{t('ForgotPassword_Intro')}</p>
          <form className="ap-form auth-form" noValidate onSubmit={onSubmit}>
            <div className="ap-field">
              <label htmlFor="fp-email">{t('Login_Email')}</label>
              <input
                id="fp-email"
                className="ap-input"
                type="email"
                autoComplete="email"
                inputMode="email"
                maxLength={254}
                placeholder={t('Login_EmailPlaceholder')}
                value={email}
                onChange={(event) => {
                  setEmail(event.target.value);
                  setError(null);
                }}
                aria-invalid={error ? 'true' : undefined}
                aria-describedby={error ? 'fp-email-err' : undefined}
              />
              {error && (
                <p id="fp-email-err" className="ap-err">
                  {error}
                </p>
              )}
            </div>
            <button type="submit" className="ap-btn ap-btn-main ap-btn-block auth-submit" disabled={pending}>
              {t('ForgotPassword_Submit')}
            </button>
          </form>
        </>
      )}
    </AuthShell>
  );
}
