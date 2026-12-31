// Détail d'un équipement.
import { Link, useLocation, useParams } from 'react-router';
import { apiFetch } from '../../../api/client.js';
import { useTexts } from '../../../i18n/TextsContext.jsx';
import LoadError from '../../../components/LoadError.jsx';
import StatusAlert from '../../../components/StatusAlert.jsx';
import { usePageData } from '../../../lib/usePageData.js';
import { BackLink } from '../../entries/EntryFields.jsx';
import { displayUrl } from '../admin.js';
import { ExternalLink, Icon, Loading, NotFound } from '../AdminUi.jsx';

export async function loadEquipment(id) {
  try {
    return await apiFetch(`/api/equipment/${id}`);
  } catch (error) {
    if (error.status === 404) return null;
    throw error;
  }
}

export default function AdminEquipmentDetailPage() {
  const { t } = useTexts();
  const { id } = useParams();
  const location = useLocation();
  const page = usePageData(() => loadEquipment(id));
  const back = <BackLink to="/admin/materiel">{t('AdminEquipment_Back')}</BackLink>;

  if (page.error) return <div className="ap-main">{back}<LoadError onRetry={page.reload} /></div>;
  if (page.loading) return <Loading>{back}</Loading>;
  if (!page.data) return <NotFound back={back} />;

  const item = page.data;
  return (
    <div className="ap-main">
      {back}
      {location.state?.notice && <StatusAlert kind="ok" style={{ marginTop: 8 }}>{location.state.notice}</StatusAlert>}
      <div className="ap-top ad-title">
        <h1 className="ap-h1">{item.name}</h1>
        <Link to={`/admin/materiel/${item.id}/modifier`} className="ap-btn ap-btn-line">{t('AdminEquipment_EditButton')}</Link>
      </div>
      <div className="ap-grid2" style={{ alignItems: 'start' }}>
        <div className="ap-card">
          <dl className="ap-dl">
            <dt>{t('AdminEquipment_Field_Category')}</dt>
            <dd>{t(`EquipmentCategory_${item.category}`)}</dd>
            <dt>{t('AdminEquipment_Field_Order')}</dt>
            <dd>{item.displayOrder}</dd>
            <dt>{t('AdminEquipment_Field_Description')}</dt>
            <dd className="ad-wrap">{item.description}</dd>
            <dt>{t('AdminEquipment_Field_Affiliate')}</dt>
            <dd className="ad-wrap"><ExternalLink href={item.affiliateUrl}>{displayUrl(item.affiliateUrl, 60)}</ExternalLink></dd>
            <dt>{t('AdminEquipment_Field_ImageShort')}</dt>
            <dd>
              {item.imageUrl ? <img className="ad-thumb" src={item.imageUrl} alt={item.name} /> : <span className="ap-muted">{t('Admin_None')}</span>}
            </dd>
          </dl>
        </div>
        <div>
          <h2 className="ap-h3" style={{ marginBottom: 12 }}>{t('AdminEquipment_Preview')}</h2>
          <div className="ad-prev">
            <span className="ap-tag">{t('AdminEquipment_AffiliateTag')}</span>
            <h3 className="ap-h3" style={{ marginTop: 12 }}>{item.name}</h3>
            <p className="ap-muted" style={{ margin: '8px 0 0' }}>{item.description}</p>
            <span className="ap-btn ap-btn-line ap-btn-sm" style={{ marginTop: 16 }} aria-hidden="true">{t('AdminEquipment_SeeProduct')}</span>
          </div>
        </div>
      </div>
      <div className="ad-del">
        <Link to={`/admin/materiel/${item.id}/supprimer`} className="ap-link ap-link-danger">
          <Icon name="trash" size={18} />&nbsp;{t('AdminEquipment_Delete')}
        </Link>
      </div>
    </div>
  );
}
