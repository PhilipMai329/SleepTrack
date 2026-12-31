// Page Nouveau mot de passe.
import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import { errorMessages } from '../../lib/apiErrors.js';
import { AuthShell, Field, PasswordInput, describedBy, passwordError } from './AuthParts.jsx';

export default function ResetPasswordPage() {
  const { t, language } = useTexts();
  const [searchParams] = useSearchParams();
  const token = searchParams.get('token') ?? '';
  const [state, setState] = useState('checking');
  const [email, setEmail] = useState('');
  const [password, setPassword] = useState('');
  const [confirm, setConfirm] = useState('');
  const [errors, setErrors] = useState({});
  const [pending, setPending] = useState(false);
  const [failure, setFailure] = useState(null);

  useEffect(() => {
    let cancelled = false;
    if (!token) {
      setState('expired');
      return undefined;
    }
    apiFetch('/api/auth/reset-password/check', { method: 'POST', body: { token } })
      .then((response) => {
        if (cancelled) return;
        setEmail(response.message);
        setState('form');
      })
      .catch((error) => !cancelled && setState(error.status === 400 ? 'expired' : 'form'));
    return () => {
      cancelled = true;
    };
  }, [token]);

  async function onSubmit(event) {
    event.preventDefault();
    const next = {
      password: passwordError(password, t, language),
      confirm: confirm !== password ? t('Account_ConfirmNewPassword_Compare') : null
    };
    setErrors(next);
    setFailure(null);
    if (next.password || next.confirm) return;

    setPending(true);
    try {
      await apiFetch('/api/auth/reset-password', { method: 'POST', body: { token, newPassword: password } });
      setState('success');
    } catch (error) {
      setPending(false);
      const messages = errorMessages(error);
      if (messages.includes(t('ResetPassword_Error_InvalidLink'))) setState('expired');
      else setFailure(error.status === 0 ? t('Login_Error_Network') : messages[0] ?? t('Common_LoadError'));
    }
  }

  if (state === 'checking') return <AuthShell labelledBy="reset-title"><h1 id="reset-title" className="ap-h1">{t('ResetPassword_Heading')}</h1></AuthShell>;

  return (
    <AuthShell labelledBy="reset-title">
      <h1 id="reset-title" className="ap-h1">
        {t('ResetPassword_Heading')}
      </h1>
      {state === 'success' && (
        <>
          <StatusAlert kind="ok" style={{ marginTop: 24 }}>
            <p style={{ fontWeight: 600 }}>{t('ResetPassword_Done')}</p>
            <p>{t('ResetPassword_Done_Help')}</p>
          </StatusAlert>
          <Link to="/connexion" className="ap-btn ap-btn-main" style={{ marginTop: 24 }} state={{ email }}>
            {t('Login_Submit')}
          </Link>
        </>
      )}
      {state === 'expired' && (
        <>
          <StatusAlert kind="err" style={{ marginTop: 24 }}>
            <p style={{ fontWeight: 600 }}>{t('ResetPassword_Expired')}</p>
            <p>{t('ResetPassword_Expired_Help')}</p>
          </StatusAlert>
          <Link to="/mot-de-passe-oublie" className="ap-btn ap-btn-main" style={{ marginTop: 24 }}>
            {t('ResetPassword_RequestNewLink')}
          </Link>
        </>
      )}
      {state === 'form' && (
        <>
          {email && <p className="ap-sub auth-sub">{t('ResetPassword_ForAccount', email)}</p>}
          {failure && (
            <StatusAlert kind="err" style={{ marginTop: 24 }}>
              {failure}
            </StatusAlert>
          )}
          <form className="ap-form auth-form" noValidate onSubmit={onSubmit}>
            <Field id="rp-pw" label={t('Account_NewPassword')} help={t('Password_Rules')} error={errors.password}>
              <PasswordInput
                id="rp-pw"
                value={password}
                autoComplete="new-password"
                onChange={(value) => {
                  setPassword(value);
                  setErrors({ ...errors, password: null });
                }}
                invalid={Boolean(errors.password)}
                describedBy={describedBy('rp-pw', { help: true, error: errors.password })}
              />
            </Field>
            <Field id="rp-pw2" label={t('Account_ConfirmNewPassword')} error={errors.confirm}>
              <PasswordInput
                id="rp-pw2"
                value={confirm}
                autoComplete="new-password"
                onChange={(value) => {
                  setConfirm(value);
                  setErrors({ ...errors, confirm: null });
                }}
                invalid={Boolean(errors.confirm)}
                describedBy={describedBy('rp-pw2', { error: errors.confirm })}
              />
            </Field>
            <button type="submit" className="ap-btn ap-btn-main ap-btn-block auth-submit" disabled={pending}>
              {t('ResetPassword_Submit')}
            </button>
          </form>
        </>
      )}
    </AuthShell>
  );
}
