// Champs des formulaires de nuits et d'habitudes.
import { useEffect, useRef } from 'react';
import { Link } from 'react-router';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { errorMessages, fieldErrors } from '../../lib/apiErrors.js';

export const described = (id, error, hint) => ({
  id,
  'aria-invalid': error ? 'true' : undefined,
  'aria-describedby': [hint && `${id}-hint`, error && `${id}-error`].filter(Boolean).join(' ') || undefined
});

export function Field({ id, label, unit, hint, error, errorAction, children }) {
  return (
    <div className="ap-field">
      <label htmlFor={id}>
        {label}
        {unit && <span className="ap-muted" style={{ fontWeight: 500 }}> ({unit})</span>}
      </label>
      {hint && <p id={`${id}-hint`} className="ap-help">{hint}</p>}
      {children}
      {error && <p id={`${id}-error`} className="ap-err">{error}{errorAction && <> {errorAction}</>}</p>}
    </div>
  );
}

export function NumberInput({ id, value, onChange, min, max, error, hint }) {
  return (
    <input
      {...described(id, error, hint)}
      className="ap-input"
      type="number"
      inputMode="numeric"
      min={min}
      max={max}
      step="1"
      value={value}
      onChange={onChange}
    />
  );
}

export function RatingGroup({ id, name, legend, value, onChange, low, high, error }) {
  return (
    <fieldset className="ap-field" style={{ border: 0, margin: 0, padding: 0 }} aria-describedby={error ? `${id}-error` : undefined}>
      <legend className="ap-legend" style={{ padding: 0, marginBottom: 8 }}>{legend}</legend>
      <div className="rg" id={id} tabIndex={-1}>
        {Array.from({ length: 10 }, (_, index) => String(index + 1)).map((note) => (
          <label key={note}>
            <input type="radio" name={name} value={note} checked={value === note} onChange={onChange} />
            <span>{note}</span>
          </label>
        ))}
      </div>
      <div className="rg-ends" aria-hidden="true"><span>{low}</span><span>{high}</span></div>
      {error && <p id={`${id}-error`} className="ap-err">{error}</p>}
    </fieldset>
  );
}

export function TextArea({ id, value, onChange, max, error }) {
  const { t } = useTexts();
  return (
    <>
      <p id={`${id}-hint`} className="ap-help">{t('Entry_CharCount', value.length, max)}</p>
      <textarea {...described(id, error, true)} className="ap-input" rows={3} value={value} onChange={onChange} />
    </>
  );
}

export function collectErrors(clientErrors, apiError, fields, t) {
  const byField = Object.fromEntries(Object.entries(clientErrors).map(([field, key]) => [field, t(key)]));
  const general = [];
  if (apiError) {
    const server = fieldErrors(apiError);
    for (const [field, message] of Object.entries(server)) {
      if (fields[field]) byField[field] = message;
      else general.push(message);
    }
    if (Object.keys(server).length === 0) general.push(...errorMessages(apiError));
    if (apiError.status === 0 || (general.length === 0 && Object.keys(byField).length === 0)) general.push(t('Entry_SaveFailed'));
  }
  return { byField, general };
}

export function ErrorSummary({ title, errors, fields, labels }) {
  const box = useRef(null);
  const count = Object.keys(errors.byField).length + errors.general.length;
  useEffect(() => {
    if (count > 0) box.current?.focus();
  }, [errors, count]);
  if (count === 0) return null;

  return (
    <div ref={box} tabIndex={-1} role="alert" className="ap-alert ap-alert-err" style={{ marginTop: 24 }}>
      <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9" /><path d="M12 7.5v5.5M12 16.5h.01" /></svg>
      <div>
        <p style={{ fontWeight: 600 }}>{title}</p>
        <ul style={{ margin: '6px 0 0', paddingLeft: 20 }}>
          {Object.keys(fields).filter((field) => errors.byField[field]).map((field) => (
            <li key={field}><a href={`#${fields[field]}`} style={{ color: 'inherit' }}>{labels[field]}</a></li>
          ))}
          {errors.general.map((message) => <li key={message}>{message}</li>)}
        </ul>
      </div>
    </div>
  );
}

export function DeleteConfirm({ title, text, confirmLabel, keepLabel, busy, error, onConfirm, onKeep }) {
  const { t } = useTexts();
  const heading = useRef(null);
  useEffect(() => heading.current?.focus(), []);
  return (
    <section className="ap-card" style={{ marginTop: 24, borderColor: 'var(--lav-rose)' }} aria-labelledby="entry-delete-title">
      <h2 id="entry-delete-title" ref={heading} tabIndex={-1} className="ap-h2">{title}</h2>
      <p style={{ margin: '12px 0 0' }}>{text}</p>
      {error && <p className="ap-err" role="alert" style={{ marginTop: 12 }}>{error}</p>}
      <div className="ap-row" style={{ marginTop: 24 }}>
        <button type="button" className="ap-btn ap-btn-danger" disabled={busy} onClick={onConfirm}>
          {busy ? t('Entry_Deleting') : confirmLabel}
        </button>
        <button type="button" className="ap-btn ap-btn-line" disabled={busy} onClick={onKeep}>{keepLabel}</button>
      </div>
    </section>
  );
}

export function BackLink({ to, children }) {
  return (
    <Link className="ap-back" to={to}>
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M15 18l-6-6 6-6" /></svg>
      {children}
    </Link>
  );
}

export function AddButton({ to, children }) {
  return (
    <Link to={to} className="ap-btn ap-btn-main">
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M12 5v14M5 12h14" /></svg>
      {children}
    </Link>
  );
}
