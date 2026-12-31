// Message quand une page ne charge pas.
import { useTexts } from '../i18n/TextsContext.jsx';
import StatusAlert from './StatusAlert.jsx';

export default function LoadError({ onRetry }) {
  const { t } = useTexts();
  return (
    <StatusAlert kind="err" style={{ marginTop: 24 }}>
      <p style={{ fontWeight: 600 }}>{t('Common_LoadError')}</p>
      <button type="button" className="ap-btn ap-btn-line ap-btn-sm" style={{ marginTop: 12 }} onClick={onRetry}>{t('Common_Retry')}</button>
    </StatusAlert>
  );
}
