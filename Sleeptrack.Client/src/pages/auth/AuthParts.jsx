// Éléments communs des pages de connexion.
import { useState } from 'react';
import { Link } from 'react-router';
import AuthLayout from '../../components/AuthLayout.jsx';
import { useTexts } from '../../i18n/TextsContext.jsx';

export function AuthShell({ children, wide = false, labelledBy }) {
  return (
    <AuthLayout><section className={wide ? 'auth-wide' : undefined} aria-labelledby={labelledBy}>{children}</section></AuthLayout>
  );
}

export function BackLink({ to, children }) {
  return (
    <Link className="ap-back" to={to}>
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
        <path d="m15 18-6-6 6-6" />
      </svg>
      {children}
    </Link>
  );
}

export function PasswordInput({ id, value, onChange, autoComplete, invalid, describedBy, disabled }) {
  const { t } = useTexts();
  const [shown, setShown] = useState(false);
  return (
    <div className="ap-pass">
      <input
        id={id}
        className="ap-input"
        type={shown ? 'text' : 'password'}
        autoComplete={autoComplete}
        maxLength={1024}
        value={value}
        disabled={disabled}
        onChange={(event) => onChange(event.target.value)}
        aria-invalid={invalid ? 'true' : undefined}
        aria-describedby={describedBy}
      />
      <button
        type="button"
        className="ap-eye"
        aria-pressed={shown}
        aria-label={t(shown ? 'Login_HidePassword' : 'Login_ShowPassword')}
        disabled={disabled}
        onClick={() => setShown((value) => !value)}
      >
        {shown ? (
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M3 3l18 18M10.6 6.1A9.8 9.8 0 0 1 12 6c5 0 8.5 4.5 9.5 6a15 15 0 0 1-2.6 3.2M6.6 7.6C4.6 8.9 3.2 10.8 2.5 12c1 1.5 4.5 6 9.5 6 1.6 0 3-.4 4.3-1.1M9.9 9.9a3 3 0 0 0 4.2 4.2" />
          </svg>
        ) : (
          <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="1.8" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
            <path d="M2.5 12C3.5 10.5 7 6 12 6s8.5 4.5 9.5 6c-1 1.5-4.5 6-9.5 6s-8.5-4.5-9.5-6Z" />
            <circle cx="12" cy="12" r="3" />
          </svg>
        )}
      </button>
    </div>
  );
}

export function Field({ id, label, help, error, children }) {
  return (
    <div className="ap-field">
      <label htmlFor={id}>{label}</label>
      {help && (
        <p id={`${id}-help`} className="ap-help">
          {help}
        </p>
      )}
      {children}
      {error && (
        <p id={`${id}-err`} className="ap-err">
          {error}
        </p>
      )}
    </div>
  );
}

export function describedBy(id, { help, error }) {
  return [help ? `${id}-help` : null, error ? `${id}-err` : null].filter(Boolean).join(' ') || undefined;
}

const EMAIL = /^[^@\s]+@[^@\s]+\.[^@\s]+$/;

export function emailError(email, t) {
  const value = email.trim();
  if (!value) return t('Login_Email_Required');
  return EMAIL.test(value) ? null : t('Login_Email_Invalid');
}

export function passwordError(password, t, language) {
  if (!password) return t('Account_Password_Required');
  const missing = [
    [/[A-ZÀ-Þ]/, 'Password_Part_Upper'],
    [/[a-zß-ÿ]/, 'Password_Part_Lower'],
    [/\d/, 'Password_Part_Digit'],
    [/[^\p{L}\p{N}]/u, 'Password_Part_Symbol']
  ]
    .filter(([pattern]) => !pattern.test(password))
    .map(([, key]) => t(key));
  if (password.length < 8 && missing.length === 0) return t('Password_TooShort');
  if (missing.length === 0) return null;
  const list = new Intl.ListFormat(language, { style: 'long', type: 'conjunction' }).format(missing);
  return password.length < 8 ? t('Password_TooShortAndAdd', list) : t('Password_Add', list);
}
