// Pages d'information et d'erreur.
import { Link } from 'react-router';
import { useTexts } from '../../i18n/TextsContext.jsx';

export function PrivacyPage() {
  const { t } = useTexts();
  const sections = ['Data', 'Use', 'Payments', 'Rights'];
  return (
    <div className="ap-main ap-narrow">
      <h1 className="ap-h1">{t('Privacy_Title')}</h1>
      <p className="ap-sub">{t('Privacy_Effective')}</p>
      <div className="pv-sections">
        {sections.map((name) => (
          <section key={name} aria-labelledby={`pv-${name}`}>
            <h2 id={`pv-${name}`} className="ap-h2">
              {t(`Privacy_${name}_Title`)}
            </h2>
            <p>{t(`Privacy_${name}_Body`)}</p>
            {name === 'Rights' && (
              <Link className="ap-link" to="/profil">
                {t('Privacy_GoToProfile')}
              </Link>
            )}
          </section>
        ))}
      </div>
    </div>
  );
}

export function NotFoundPage() {
  const { t } = useTexts();
  return (
    <div className="ap-main ap-tight err-main">
      <p className="ap-tag err-tag">{t('NotFound_Tag')}</p>
      <h1 className="ap-h1 err-title">{t('NotFound_Title')}</h1>
      <p className="ap-sub">{t('NotFound_Body')}</p>
      <div className="ap-row err-actions">
        <Link to="/" className="ap-btn ap-btn-main">
          {t('Error_Home')}
        </Link>
        <Link to="/articles" className="ap-link">
          {t('NotFound_Articles')}
        </Link>
      </div>
    </div>
  );
}

export function ServerErrorPage({ requestId, onRetry }) {
  const { t } = useTexts();
  return (
    <div className="ap-main ap-tight err-main">
      <p className="ap-tag ap-tag-warn err-tag">{t('ServerError_Tag')}</p>
      <h1 className="ap-h1 err-title">{t('ServerError_Title')}</h1>
      <p className="ap-sub">{t('ServerError_Body')}</p>
      <div className="ap-row err-actions">
        <button type="button" className="ap-btn ap-btn-main" onClick={onRetry ?? (() => window.location.reload())}>
          {t('Common_Retry')}
        </button>
        <a href="/" className="ap-link">
          {t('Error_Home')}
        </a>
      </div>
      {requestId && (
        <p className="ap-help err-id">
          {t('ServerError_RequestId')} <code>{requestId}</code>
        </p>
      )}
    </div>
  );
}
