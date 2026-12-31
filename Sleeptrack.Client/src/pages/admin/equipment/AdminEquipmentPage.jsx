// Liste de l'équipement.
import { Link, useLocation } from 'react-router';
import { useTexts } from '../../../i18n/TextsContext.jsx';
import LoadError from '../../../components/LoadError.jsx';
import StatusAlert from '../../../components/StatusAlert.jsx';
import Pagination from '../../../components/Pagination.jsx';
import ListFilters from '../../../components/ListFilters.jsx';
import { usePagedList } from '../../../lib/usePagedList.js';
import { EQUIPMENT_FILTERS } from '../../../lib/equipmentFilters.js';
import { hasFilters, PAGE_SIZE } from '../../../lib/listQuery.js';
import { AddButton } from '../../entries/EntryFields.jsx';
import { displayUrl } from '../admin.js';
import { ExternalLink, Loading } from '../AdminUi.jsx';

export default function AdminEquipmentPage() {
  const { t } = useTexts();
  const location = useLocation();
  const page = usePagedList('/api/admin/equipment', EQUIPMENT_FILTERS);

  const title = <h1 className="ap-h1">{t('AdminEquipment_Title')}</h1>;
  if (page.error) return <div className="ap-main">{title}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <Loading>{title}</Loading>;

  const items = page.list.items;
  const filtered = hasFilters(page.values);
  const empty = page.list.totalCount === 0 && !filtered;
  const notice = location.state?.notice;
  return (
    <div className="ap-main">
      <div className="ap-top">
        {title}
        <div className="ap-row">
          <Link to="/equipement" className="ap-link">{t('Admin_SeePublicPage')}</Link>
          {!empty && <AddButton to="/admin/materiel/nouveau">{t('AdminEquipment_Add')}</AddButton>}
        </div>
      </div>
      {notice && <StatusAlert kind="ok" style={{ marginBottom: 24 }}>{notice}</StatusAlert>}

      {!empty && (
        <ListFilters key={JSON.stringify(page.values)} filters={EQUIPMENT_FILTERS} values={page.values} onApply={page.setFilters} />
      )}

      {empty ? (
        <div className="ap-empty">
          <p>{t('AdminEquipment_Empty')}</p>
          <Link to="/admin/materiel/nouveau" className="ap-btn ap-btn-main">{t('AdminEquipment_EmptyAction')}</Link>
        </div>
      ) : items.length === 0 ? (
        <div className="ap-empty"><p>{t('Filters_NoResults')}</p></div>
      ) : (
        <div className="ap-tablebox">
          <table className="ap-table admin-table">
            <thead>
              <tr>
                <th scope="col" className="ap-num">{t('AdminEquipment_Col_Order')}</th>
                <th scope="col">{t('AdminEquipment_Col_Name')}</th>
                <th scope="col">{t('AdminEquipment_Col_Category')}</th>
                <th scope="col">{t('AdminEquipment_Col_Link')}</th>
                <th scope="col"><span className="ap-sr">{t('Admin_Col_Actions')}</span></th>
              </tr>
            </thead>
            <tbody>
              {items.map((item) => (
                <tr key={item.id}>
                  <td className="ap-num" data-label={t('AdminEquipment_Col_Order')}>{item.displayOrder}</td>
                  <td data-label={t('AdminEquipment_Col_Name')}>
                    <Link className="row-link" to={`/admin/materiel/${item.id}`} style={{ display: 'inline-block', maxWidth: 340, whiteSpace: 'normal' }}>{item.name}</Link>
                  </td>
                  <td data-label={t('AdminEquipment_Col_Category')}>{t(`EquipmentCategory_${item.category}`)}</td>
                  <td data-label={t('AdminEquipment_Col_Link')}><ExternalLink href={item.affiliateUrl} className="ap-small">{displayUrl(item.affiliateUrl, 22)}</ExternalLink></td>
                  <td data-label={t('Admin_Col_Actions')}>
                    <Link to={`/admin/materiel/${item.id}/modifier`} className="ap-link" style={{ minHeight: 32 }}>
                      {t('Admin_Edit')}<span className="ap-sr"> {item.name}</span>
                    </Link>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={page.list.totalCount} shown={items.length} onChange={page.setPage} />
    </div>
  );
}
