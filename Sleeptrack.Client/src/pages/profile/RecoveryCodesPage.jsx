// Codes de récupération.
import { useState } from 'react';
import { Navigate, useLocation, useNavigate } from 'react-router';
import { useTexts } from '../../i18n/TextsContext.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import { CopyIcon } from './EnableTwoFactorPage.jsx';

function DownloadIcon() {
  return (
    <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M12 3v12m0 0-4-4m4 4 4-4M5 21h14" />
    </svg>
  );
}

export default function RecoveryCodesPage() {
  const { t } = useTexts();
  const location = useLocation();
  const navigate = useNavigate();
  const [saved, setSaved] = useState(false);
  const [copied, setCopied] = useState(false);
  const codes = location.state?.codes;

  if (!codes?.length) return <Navigate to="/profil" replace />;

  const text = `${t('TwoFactor_Codes_FileTitle')}\n\n${codes.join('\n')}\n`;

  function download() {
    const url = URL.createObjectURL(new Blob([text], { type: 'text/plain;charset=utf-8' }));
    const link = document.createElement('a');
    link.href = url;
    link.download = 'sleeptrack-codes-recuperation.txt';
    document.body.appendChild(link);
    link.click();
    link.remove();
    URL.revokeObjectURL(url);
  }

  async function copy() {
    try {
      await navigator.clipboard.writeText(codes.join('\n'));
      setCopied(true);
    } catch {
      setCopied(false);
    }
  }

  function finish(event) {
    event.preventDefault();
    navigate('/profil', { replace: true, state: { twoFactorSaved: true } });
  }

  return (
    <div className="ap-main ap-narrow">
      {location.state?.justEnabled && (
        <StatusAlert kind="ok">
          <p style={{ fontWeight: 600 }}>{t('TwoFactor_Enabled_Title')}</p>
          <p>{t('TwoFactor_Enabled_Text')}</p>
        </StatusAlert>
      )}
      <h1 className="ap-h1 tf-codes-title">{t('TwoFactor_Codes_Title')}</h1>
      <p className="ap-sub">{t('TwoFactor_Codes_Intro')}</p>
      <div className="ap-card tf-card">
        <ul className="tf-codes" aria-label={t('TwoFactor_Codes_Label', codes.length)}>
          {codes.map((code) => (
            <li key={code}>{code}</li>
          ))}
        </ul>
        <div className="ap-row" style={{ marginTop: 20 }}>
          <button type="button" className="ap-btn ap-btn-soft ap-btn-sm" onClick={download}>
            <DownloadIcon />
            {t('TwoFactor_Codes_Download')}
          </button>
          <button type="button" className="ap-btn ap-btn-soft ap-btn-sm" onClick={copy}>
            <CopyIcon />
            {t('TwoFactor_Codes_Copy')}
          </button>
          <p className="ap-sr" role="status">
            {copied ? t('TwoFactor_Copied') : ''}
          </p>
        </div>
      </div>
      <form className="ap-form" style={{ marginTop: 32 }} onSubmit={finish}>
        <label className="ap-check">
          <input type="checkbox" checked={saved} onChange={(event) => setSaved(event.target.checked)} />
          {t('TwoFactor_Codes_Saved')}
        </label>
        <div className="ap-row">
          <button type="submit" className="ap-btn ap-btn-main" disabled={!saved}>
            {t('TwoFactor_Codes_Finish')}
          </button>
          {!saved && <span className="ap-help">{t('TwoFactor_Codes_FinishHelp')}</span>}
        </div>
      </form>
    </div>
  );
}
