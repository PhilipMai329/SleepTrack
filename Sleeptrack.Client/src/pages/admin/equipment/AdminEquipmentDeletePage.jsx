// Suppression d'un équipement.
import { useParams } from 'react-router';
import { useTexts } from '../../../i18n/TextsContext.jsx';
import LoadError from '../../../components/LoadError.jsx';
import { usePageData } from '../../../lib/usePageData.js';
import { BackLink } from '../../entries/EntryFields.jsx';
import { displayUrl } from '../admin.js';
import { Loading, NotFound } from '../AdminUi.jsx';
import AdminDeletePage from '../AdminDeletePage.jsx';
import { loadEquipment } from './AdminEquipmentDetailPage.jsx';

export default function AdminEquipmentDeletePage() {
  const { t } = useTexts();
  const { id } = useParams();
  const page = usePageData(() => loadEquipment(id));
  const back = <BackLink to={`/admin/materiel/${id}`}>{t('AdminEquipment_BackToItem')}</BackLink>;

  if (page.error) return <div className="ap-main ap-tight">{back}<LoadError onRetry={page.reload} /></div>;
  if (page.loading) return <Loading className="ap-main ap-tight">{back}</Loading>;
  if (!page.data) return <NotFound back={<BackLink to="/admin/materiel">{t('AdminEquipment_Back')}</BackLink>} />;

  const item = page.data;
  return (
    <AdminDeletePage
      back={back}
      backTo={`/admin/materiel/${id}`}
      title={t('AdminEquipment_DeleteTitle', item.name)}
      text={t('AdminEquipment_DeleteText')}
      summary={[
        [t('AdminEquipment_Field_Category'), t(`EquipmentCategory_${item.category}`)],
        [t('AdminEquipment_Field_LinkShort'), displayUrl(item.affiliateUrl, 60)]
      ]}
      deleteUrl={`/api/equipment/${id}`}
      confirmLabel={t('AdminEquipment_Delete')}
      keepLabel={t('AdminEquipment_Keep')}
      doneTo="/admin/materiel"
      doneNotice={t('AdminEquipment_Deleted', item.name)}
    />
  );
}
