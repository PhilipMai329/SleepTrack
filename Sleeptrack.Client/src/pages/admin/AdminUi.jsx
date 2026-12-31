// Éléments communs de l'administration.
import { useEffect, useRef } from 'react';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { fieldErrors, errorMessages } from '../../lib/apiErrors.js';
import { isSingular } from '../../format.js';
import { described } from '../entries/EntryFields.jsx';

const ICONS = {
  plus: <path d="M12 5v14M5 12h14" />,
  lock: <><rect x="5" y="11" width="14" height="9" rx="2" /><path d="M8 11V8a4 4 0 0 1 8 0v3" /></>,
  ext: <path d="M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5" />,
  trash: <path d="M4 7h16M10 11v6M14 11v6M6 7l1 13h10l1-13M9 7V4h6v3" />
};

export function Icon({ name, size = 20 }) {
  return (
    <svg width={size} height={size} viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      {ICONS[name]}
    </svg>
  );
}

export function ExternalLink({ href, children, className }) {
  const { t } = useTexts();
  return (
    <a href={href} target="_blank" rel="noopener noreferrer" className={className}>
      {children}&nbsp;<Icon name="ext" size={14} /><span className="ap-sr"> {t('Admin_NewTab')}</span>
    </a>
  );
}

export function Select({ id, value, onChange, error, hint, children, className = 'ap-input', ...rest }) {
  return (
    <select {...described(id, error, hint)} className={className} value={value} onChange={onChange} {...rest}>
      {children}
    </select>
  );
}

export function formErrors(clientErrors, apiError, fields, t) {
  const byField = Object.fromEntries(Object.entries(clientErrors).map(([field, key]) => [field, t(key)]));
  const general = [];
  if (apiError) {
    const server = fieldErrors(apiError);
    for (const [field, message] of Object.entries(server)) {
      if (fields.includes(field)) byField[field] = message;
      else general.push(message);
    }
    if (Object.keys(server).length === 0) general.push(...errorMessages(apiError));
    if (apiError.status === 0 || (general.length === 0 && Object.keys(byField).length === 0)) general.push(t('Admin_SaveFailed'));
  }
  return { byField, general };
}

export function FormErrorAlert({ title, errors }) {
  const { t, language } = useTexts();
  const box = useRef(null);
  const count = Object.keys(errors.byField).length;
  const shown = count + errors.general.length > 0;
  useEffect(() => {
    if (shown) box.current?.focus();
  }, [errors, shown]);
  if (!shown) return null;
  const fix = count === 0 ? null : isSingular(count, language) ? t('Admin_ErrorCount_One') : t('Admin_ErrorCount', count);
  return (
    <div ref={box} tabIndex={-1} role="alert" className="ap-alert ap-alert-err" style={{ marginTop: 24 }}>
      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9" /><path d="M12 7.5v5.5M12 16.5h.01" /></svg>
      <div>
        <p style={{ fontWeight: 600 }}>{[title, fix].filter(Boolean).join(' ')}</p>
        {errors.general.map((message) => <p key={message} style={{ marginTop: 2 }}>{message}</p>)}
      </div>
    </div>
  );
}

export function NotFound({ back }) {
  const { t } = useTexts();
  return (
    <div className="ap-main ap-narrow">
      {back}
      <h1 className="ap-h1" style={{ marginTop: 8 }}>{t('Admin_NotFound')}</h1>
      <p className="ap-sub">{t('Admin_NotFoundText')}</p>
    </div>
  );
}

export function Loading({ className = 'ap-main', children }) {
  const { t } = useTexts();
  return (
    <div className={className} aria-busy="true">
      {children}
      <p className="ap-muted" role="status">{t('App_Loading')}</p>
    </div>
  );
}
