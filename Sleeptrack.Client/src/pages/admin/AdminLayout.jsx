// Mise en page de l'administration.
import { Link, Outlet } from 'react-router';
import { useAuth } from '../../auth/AuthContext.jsx';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { isAdmin } from './admin.js';

export default function AdminLayout() {
  const { user } = useAuth();
  if (!isAdmin(user)) return <AccessDenied />;

  return <Outlet />;
}

export function AccessDenied() {
  const { t } = useTexts();
  const { user } = useAuth();
  return (
    <div className="ap-main ap-tight" style={{ paddingTop: 96 }}>
      <p className="ap-tag ap-tag-warn" style={{ margin: 0 }}>{t('AccessDenied_Code')}</p>
      <h1 className="ap-h1" style={{ marginTop: 16 }}>{t('AccessDenied_Title')}</h1>
      <p className="ap-sub">{t('AccessDenied_Text', user?.email ?? '')}</p>
      <div className="ap-row" style={{ marginTop: 32 }}>
        <Link to="/tableau-de-bord" className="ap-btn ap-btn-main">{t('AccessDenied_Dashboard')}</Link>
        <Link to="/" className="ap-link">{t('AccessDenied_Home')}</Link>
      </div>
    </div>
  );
}
