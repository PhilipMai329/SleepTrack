// Page d'inscription.
import { useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { fieldErrors as apiFieldErrors } from '../../lib/apiErrors.js';
import { AuthShell, Field, PasswordInput, describedBy, emailError, passwordError } from './AuthParts.jsx';
import GoogleSignInButton from '../../components/GoogleSignInButton.jsx';

function browserTimeZone() {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || 'America/Toronto';
  } catch {
    return 'America/Toronto';
  }
}

const FIELD_ORDER = ['email', 'password', 'confirm', 'dateOfBirth', 'targetSleepHours', 'goal', 'consent'];
const FIELD_IDS = {
  email: 'rg-email',
  password: 'rg-pw',
  confirm: 'rg-pw2',
  dateOfBirth: 'rg-dob',
  targetSleepHours: 'rg-target',
  goal: 'rg-goal',
  consent: 'rg-consent'
};

export default function RegisterPage() {
  const { t, language } = useTexts();
  const { setSession } = useAuth();
  const navigate = useNavigate();
  const summary = useRef(null);
  const [form, setForm] = useState({
    email: '',
    password: '',
    confirm: '',
    dateOfBirth: '',
    targetSleepHours: '8',
    goal: '',
    consent: false
  });
  const [errors, setErrors] = useState({});
  const [duplicate, setDuplicate] = useState(false);
  const [generalError, setGeneralError] = useState(null);
  const [pending, setPending] = useState(false);

  function update(name, value) {
    setForm((current) => ({ ...current, [name]: value }));
    setErrors((current) => ({ ...current, [name]: null }));
    if (name === 'email') setDuplicate(false);
  }

  function validate() {
    const next = {
      email: emailError(form.email, t),
      password: passwordError(form.password, t, language),
      confirm: form.confirm !== form.password ? t('Register_Confirm_Mismatch') : null,
      dateOfBirth: form.dateOfBirth ? null : t('Account_DateOfBirth_Required'),
      targetSleepHours:
        form.targetSleepHours === '' || Number(form.targetSleepHours) < 3 || Number(form.targetSleepHours) > 14
          ? t('Register_Target_Range')
          : null,
      consent: form.consent ? null : t('Register_Consent_Required')
    };
    return Object.fromEntries(Object.entries(next).filter(([, value]) => value));
  }

  function showErrors(next) {
    setErrors(next);
    requestAnimationFrame(() => summary.current?.focus());
  }

  async function onSubmit(event) {
    event.preventDefault();
    setGeneralError(null);
    setDuplicate(false);
    const next = validate();
    if (Object.keys(next).length > 0) {
      showErrors(next);
      return;
    }

    setPending(true);
    try {
      const response = await apiFetch('/api/auth/register', {
        method: 'POST',
        body: {
          email: form.email.trim(),
          password: form.password,
          dateOfBirth: form.dateOfBirth,
          timeZone: browserTimeZone(),
          targetSleepHours: Number(form.targetSleepHours),
          goal: form.goal.trim() || null,
          consent: form.consent
        }
      });
      setSession(response, false);
      navigate('/tableau-de-bord', { replace: true });
    } catch (error) {
      setPending(false);
      if (error.status === 400) {
        const fromApi = apiFieldErrors(error);
        const taken = Object.values(error.body?.errors ?? {}).flat().includes(t('Register_Error_DuplicateEmail'));
        setDuplicate(taken);
        showErrors({ ...fromApi, ...(taken ? { email: t('Register_Error_DuplicateEmail') } : {}) });
      } else {
        setGeneralError(error.status === 0 ? t('Login_Error_Network') : t('Register_Error_Generic'));
      }
    }
  }

  const listed = FIELD_ORDER.filter((name) => errors[name]);
  const fieldLabels = {
    email: t('Login_Email'),
    password: t('Login_Password'),
    confirm: t('Register_Confirm'),
    dateOfBirth: t('Account_DateOfBirth'),
    targetSleepHours: t('Account_TargetSleepHours'),
    goal: t('Account_Goal'),
    consent: t('Register_Consent_Short')
  };

  return (
    <AuthShell wide labelledBy="register-title">
      <h1 id="register-title" className="ap-h1">
        {t('Register_Heading')}
      </h1>
      <p className="ap-sub auth-sub">{t('Register_Intro')}</p>

      {listed.length > 0 && (
        <div className="ap-alert ap-alert-err auth-block" role="alert" tabIndex={-1} ref={summary}>
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <circle cx="12" cy="12" r="9" />
            <path d="M12 7.5v5.5M12 16.5h.01" />
          </svg>
          <div>
            <p style={{ fontWeight: 600 }}>
              {listed.length === 1 ? t('Register_Errors_One') : t('Register_Errors_Many', listed.length)}
            </p>
            <ul className="auth-error-list">
              {listed.map((name) => (
                <li key={name}>
                  <a href={`#${FIELD_IDS[name]}`}>{fieldLabels[name]}</a>
                </li>
              ))}
            </ul>
          </div>
        </div>
      )}
      {generalError && (
        <div className="ap-alert ap-alert-err auth-block" role="alert">
          <p style={{ fontWeight: 600 }}>{generalError}</p>
        </div>
      )}

      <form className="ap-form auth-form" noValidate onSubmit={onSubmit}>
        <fieldset className="fs">
          <legend className="ap-h3">{t('Register_Section_Account')}</legend>
          <div className="ap-field">
            <label htmlFor="rg-email">{t('Login_Email')}</label>
            <input
              id="rg-email"
              className="ap-input"
              type="email"
              autoComplete="email"
              inputMode="email"
              maxLength={254}
              placeholder={t('Login_EmailPlaceholder')}
              value={form.email}
              onChange={(event) => update('email', event.target.value)}
              aria-invalid={errors.email ? 'true' : undefined}
              aria-describedby={errors.email ? 'rg-email-err' : undefined}
            />
            {errors.email && (
              <p id="rg-email-err" className="ap-err">
                {errors.email}
                {duplicate && (
                  <>
                    {' '}
                    <Link to="/connexion" state={{ email: form.email.trim() }}>
                      {t('Login_Submit')}
                    </Link>{' '}
                    {t('Register_Duplicate_Or')}{' '}
                    <Link to="/mot-de-passe-oublie" state={{ email: form.email.trim() }}>
                      {t('Register_Duplicate_Reset')}
                    </Link>
                    .
                  </>
                )}
              </p>
            )}
          </div>
          <Field id="rg-pw" label={t('Login_Password')} help={t('Password_Rules')} error={errors.password}>
            <PasswordInput
              id="rg-pw"
              value={form.password}
              autoComplete="new-password"
              onChange={(value) => update('password', value)}
              invalid={Boolean(errors.password)}
              describedBy={describedBy('rg-pw', { help: true, error: errors.password })}
            />
          </Field>
          <Field id="rg-pw2" label={t('Register_Confirm')} error={errors.confirm}>
            <PasswordInput
              id="rg-pw2"
              value={form.confirm}
              autoComplete="new-password"
              onChange={(value) => update('confirm', value)}
              invalid={Boolean(errors.confirm)}
              describedBy={describedBy('rg-pw2', { error: errors.confirm })}
            />
          </Field>
        </fieldset>

        <fieldset className="fs">
          <legend className="ap-h3">{t('Register_Section_Tracking')}</legend>
          <p className="ap-help">{t('Register_TrackingHelp')}</p>
          <div className="ap-grid2 auth-grid">
            <Field id="rg-dob" label={t('Account_DateOfBirth')} error={errors.dateOfBirth}>
              <input
                id="rg-dob"
                className="ap-input"
                type="date"
                value={form.dateOfBirth}
                onChange={(event) => update('dateOfBirth', event.target.value)}
                aria-invalid={errors.dateOfBirth ? 'true' : undefined}
                aria-describedby={describedBy('rg-dob', { error: errors.dateOfBirth })}
              />
            </Field>
            <Field id="rg-target" label={t('Account_TargetSleepHours')} error={errors.targetSleepHours}>
              <input
                id="rg-target"
                className="ap-input"
                type="number"
                min="3"
                max="14"
                step="0.5"
                value={form.targetSleepHours}
                onChange={(event) => update('targetSleepHours', event.target.value)}
                aria-invalid={errors.targetSleepHours ? 'true' : undefined}
                aria-describedby={describedBy('rg-target', { error: errors.targetSleepHours })}
              />
            </Field>
          </div>
          <Field id="rg-goal" label={t('Account_Goal')} error={errors.goal}>
            <input
              id="rg-goal"
              className="ap-input"
              type="text"
              maxLength={500}
              placeholder={t('Account_GoalPlaceholder')}
              value={form.goal}
              onChange={(event) => update('goal', event.target.value)}
            />
          </Field>
        </fieldset>

        <div className="ap-field auth-consent">
          <label className="ap-check" htmlFor="rg-consent">
            <input
              id="rg-consent"
              type="checkbox"
              checked={form.consent}
              onChange={(event) => update('consent', event.target.checked)}
              aria-invalid={errors.consent ? 'true' : undefined}
              aria-describedby={errors.consent ? 'rg-consent-e' : undefined}
            />
            {t('Register_Consent')}
          </label>
          {errors.consent && (
            <p id="rg-consent-e" className="ap-err auth-consent-err">
              {errors.consent}
            </p>
          )}
          <Link className="ap-link ap-small" to="/confidentialite">
            {t('Register_PrivacyLink')}
          </Link>
        </div>

        <button type="submit" className="ap-btn ap-btn-main ap-btn-block auth-submit" disabled={pending}>
          {pending ? t('Register_Pending') : t('Register_Submit')}
        </button>
        <p className="auth-note">
          {t('Register_AlreadyAccount')} <Link to="/connexion">{t('Login_Submit')}</Link>
        </p>
      </form>
      <GoogleSignInButton text="signup_with" />
    </AuthShell>
  );
}
