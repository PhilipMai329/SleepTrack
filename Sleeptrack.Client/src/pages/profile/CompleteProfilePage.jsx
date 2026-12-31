// Page Compléter mon profil.
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { fieldErrors as apiFieldErrors } from '../../lib/apiErrors.js';
import { Field, describedBy } from '../auth/AuthParts.jsx';

function browserTimeZone() {
  try {
    return Intl.DateTimeFormat().resolvedOptions().timeZone || 'America/Toronto';
  } catch {
    return 'America/Toronto';
  }
}

export default function CompleteProfilePage() {
  const { t } = useTexts();
  const { setUser } = useAuth();
  const navigate = useNavigate();
  const [form, setForm] = useState({ dateOfBirth: '', targetSleepHours: '8', goal: '', consent: false });
  const [errors, setErrors] = useState({});
  const [generalError, setGeneralError] = useState(null);
  const [pending, setPending] = useState(false);

  function update(name, value) {
    setForm((current) => ({ ...current, [name]: value }));
    setErrors((current) => ({ ...current, [name]: null }));
  }

  async function onSubmit(event) {
    event.preventDefault();
    setGeneralError(null);
    const next = Object.fromEntries(Object.entries({
      dateOfBirth: form.dateOfBirth ? null : t('Account_DateOfBirth_Required'),
      targetSleepHours:
        form.targetSleepHours === '' || Number(form.targetSleepHours) < 3 || Number(form.targetSleepHours) > 14
          ? t('Register_Target_Range')
          : null,
      consent: form.consent ? null : t('Register_Consent_Required')
    }).filter(([, value]) => value));
    if (Object.keys(next).length > 0) {
      setErrors(next);
      return;
    }

    setPending(true);
    try {
      const user = await apiFetch('/api/users/me/complete-profile', {
        method: 'POST',
        body: {
          dateOfBirth: form.dateOfBirth,
          timeZone: browserTimeZone(),
          targetSleepHours: Number(form.targetSleepHours),
          goal: form.goal.trim() || null,
          consent: form.consent
        }
      });
      setUser(user);
      navigate('/tableau-de-bord', { replace: true });
    } catch (error) {
      setPending(false);
      if (error.status === 400) setErrors(apiFieldErrors(error));
      else setGeneralError(error.status === 0 ? t('Login_Error_Network') : t('Register_Error_Generic'));
    }
  }

  return (
    <div className="ap-main ap-narrow">
      <h1 className="ap-h1">{t('CompleteProfile_Title')}</h1>
      <p className="ap-sub">{t('CompleteProfile_Intro')}</p>
      {generalError && (
        <div className="ap-alert ap-alert-err" role="alert">
          <p style={{ fontWeight: 600 }}>{generalError}</p>
        </div>
      )}
      <form className="ap-form ap-card" noValidate onSubmit={onSubmit}>
        <div className="ap-grid2">
          <Field id="cp-dob" label={t('Account_DateOfBirth')} error={errors.dateOfBirth}>
            <input
              id="cp-dob"
              className="ap-input"
              type="date"
              value={form.dateOfBirth}
              onChange={(event) => update('dateOfBirth', event.target.value)}
              aria-invalid={errors.dateOfBirth ? 'true' : undefined}
              aria-describedby={describedBy('cp-dob', { error: errors.dateOfBirth })}
            />
          </Field>
          <Field id="cp-target" label={t('Account_TargetSleepHours')} error={errors.targetSleepHours}>
            <input
              id="cp-target"
              className="ap-input"
              type="number"
              min="3"
              max="14"
              step="0.5"
              value={form.targetSleepHours}
              onChange={(event) => update('targetSleepHours', event.target.value)}
              aria-invalid={errors.targetSleepHours ? 'true' : undefined}
              aria-describedby={describedBy('cp-target', { error: errors.targetSleepHours })}
            />
          </Field>
        </div>
        <Field id="cp-goal" label={t('Account_Goal')} error={errors.goal}>
          <input
            id="cp-goal"
            className="ap-input"
            type="text"
            maxLength={500}
            placeholder={t('Account_GoalPlaceholder')}
            value={form.goal}
            onChange={(event) => update('goal', event.target.value)}
          />
        </Field>
        <div className="ap-field auth-consent">
          <label className="ap-check" htmlFor="cp-consent">
            <input
              id="cp-consent"
              type="checkbox"
              checked={form.consent}
              onChange={(event) => update('consent', event.target.checked)}
              aria-invalid={errors.consent ? 'true' : undefined}
              aria-describedby={errors.consent ? 'cp-consent-e' : undefined}
            />
            {t('Register_Consent')}
          </label>
          {errors.consent && (
            <p id="cp-consent-e" className="ap-err auth-consent-err">
              {errors.consent}
            </p>
          )}
          <Link className="ap-link ap-small" to="/confidentialite">
            {t('Register_PrivacyLink')}
          </Link>
        </div>
        <button type="submit" className="ap-btn ap-btn-main" disabled={pending}>
          {pending ? t('CompleteProfile_Pending') : t('CompleteProfile_Submit')}
        </button>
      </form>
    </div>
  );
}
