// Actions d'un rapport.
import { useState } from 'react';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { downloadFile } from '../../lib/download.js';
import { errorMessages } from '../../lib/apiErrors.js';

function DownloadIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M12 4v11M7 10l5 5 5-5M5 20h14" />
    </svg>
  );
}

function MailIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <rect x="3" y="5" width="18" height="14" rx="2" />
      <path d="m3 7 9 6 9-6" />
    </svg>
  );
}

export default function ReportActions({ report, compact = false, onResult }) {
  const { t } = useTexts();
  const [busy, setBusy] = useState(null);

  async function download() {
    setBusy('pdf');
    try {
      await downloadFile(report.pdfUrl || `/api/reports/${report.id}/pdf`, `rapport-sleeptrack-${report.dateRangeStart}.pdf`);
    } catch {
      onResult({ kind: 'err', text: t('Reports_Pdf_Error') });
    }
    setBusy(null);
  }

  async function sendEmail() {
    setBusy('email');
    try {
      const result = await apiFetch(`/api/reports/${report.id}/email`, { method: 'POST' });
      onResult({ kind: 'ok', text: result.message });
    } catch (error) {
      onResult({ kind: 'err', text: errorMessages(error)[0] ?? t('Common_LoadError') });
    }
    setBusy(null);
  }

  if (compact) {
    return (
      <div className="ap-actions">
        <button type="button" className="ap-link" style={{ minHeight: 36 }} onClick={download} disabled={busy !== null}>
          <DownloadIcon />&nbsp;<span aria-hidden="true">{t('Reports_Pdf')}</span><span className="ap-sr">{t('Reports_DownloadPdf')}</span>
        </button>
        <button type="button" className="ap-link" style={{ minHeight: 36 }} onClick={sendEmail} disabled={busy !== null}>
          <MailIcon />&nbsp;{t('Reports_SendEmail')}
        </button>
      </div>
    );
  }

  return (
    <div className="ap-row">
      <button type="button" className="ap-btn ap-btn-main" onClick={download} disabled={busy !== null}>{t('Reports_DownloadPdf')}</button>
      <button type="button" className="ap-btn ap-btn-line" onClick={sendEmail} disabled={busy !== null}>{t('Reports_SendEmail')}</button>
    </div>
  );
}
