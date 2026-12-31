// Confirmation de suppression dans l'administration.
import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { errorMessages } from '../../lib/apiErrors.js';
import { Icon } from './AdminUi.jsx';

export default function AdminDeletePage({ back, backTo, title, text, summary, deleteUrl, confirmLabel, keepLabel, doneTo, doneNotice }) {
  const { t } = useTexts();
  const navigate = useNavigate();
  const heading = useRef(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState(null);
  useEffect(() => heading.current?.focus(), []);

  async function remove() {
    setBusy(true);
    setError(null);
    try {
      await apiFetch(deleteUrl, { method: 'DELETE' });
      navigate(doneTo, { state: { notice: doneNotice } });
    } catch (failure) {
      if (failure.status === 404) {
        navigate(doneTo, { state: { notice: doneNotice } });
        return;
      }
      setError(errorMessages(failure)[0] ?? t('Admin_DeleteFailed'));
      setBusy(false);
    }
  }

  return (
    <div className="ap-main ap-tight">
      {back}
      <div className="ap-card" style={{ marginTop: 16, borderColor: 'var(--lav-rose)' }}>
        <h1 ref={heading} tabIndex={-1} className="ap-h1" style={{ fontSize: 32 }}>{title}</h1>
        <p style={{ margin: '12px 0 0', fontSize: 17 }}>{text}</p>
        <dl className="ap-dl" style={{ marginTop: 24 }}>
          {summary.map(([label, value]) => [<dt key={`${label}-t`}>{label}</dt>, <dd key={`${label}-d`} className="ad-wrap">{value}</dd>])}
        </dl>
        {error && <p className="ap-err" role="alert" style={{ marginTop: 16 }}>{error}</p>}
        <div className="ap-row" style={{ marginTop: 32 }}>
          <button type="button" className="ap-btn ap-btn-danger" disabled={busy} onClick={remove}>
            <Icon name="trash" size={18} />
            {busy ? t('Admin_Deleting') : confirmLabel}
          </button>
          <Link to={backTo} className="ap-btn ap-btn-line">{keepLabel}</Link>
        </div>
      </div>
    </div>
  );
}
