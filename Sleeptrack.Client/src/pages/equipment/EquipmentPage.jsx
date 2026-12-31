// Page Équipement.
import { Link } from 'react-router';
import { useTexts } from '../../i18n/TextsContext.jsx';
import LoadError from '../../components/LoadError.jsx';
import Pagination from '../../components/Pagination.jsx';
import ListFilters from '../../components/ListFilters.jsx';
import { usePagedList } from '../../lib/usePagedList.js';
import { EQUIPMENT_FILTERS } from '../../lib/equipmentFilters.js';
import { hasFilters, PAGE_SIZE } from '../../lib/listQuery.js';
import { groupEquipment } from '../articles/articles.js';

function InfoIcon() {
  return (
    <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <circle cx="12" cy="12" r="9" />
      <path d="M12 11v5.5M12 7.5h.01" />
    </svg>
  );
}

function ExternalIcon() {
  return (
    <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5" />
    </svg>
  );
}

export default function EquipmentPage() {
  const { t, language } = useTexts();
  const page = usePagedList('/api/equipment', EQUIPMENT_FILTERS);

  const heading = (
    <>
      <h1 className="ap-h1">{t('Equipment_Page_Heading')}</h1>
      <p className="ap-sub">{t('Equipment_Page_Intro')}</p>
    </>
  );
  if (page.error) return <div className="ap-main">{heading}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main" aria-busy="true">{heading}</div>;

  const items = page.list.items;
  const filtered = hasFilters(page.values);
  const groups = groupEquipment(items, language);
  return (
    <div className="ap-main">
      {heading}
      <div className="eq-disclosure">
        <div className="ap-alert ap-alert-info">
          <InfoIcon />
          <div>
            <p style={{ fontWeight: 600 }}>{t('Equipment_Page_Disclosure')}</p>
            <p style={{ marginTop: 2 }}>{t('Equipment_Page_Commission')}</p>
          </div>
        </div>
      </div>

      {(filtered || page.list.totalCount > 0) && (
        <ListFilters key={JSON.stringify(page.values)} filters={EQUIPMENT_FILTERS} values={page.values} onApply={page.setFilters} />
      )}

      {groups.length === 0 && (
        <div className="ap-empty eq-empty">
          <p>{t(filtered ? 'Filters_NoResults' : 'Equipment_Page_Empty')}</p>
          <Link to="/articles" className="ap-btn ap-btn-line ap-btn-sm">{t('Equipment_Page_ReadArticles')}</Link>
        </div>
      )}

      {groups.map((group) => {
        const headingId = `categorie-${group.category.toLowerCase()}`;
        return (
          <section key={group.category} className="eq-cat" aria-labelledby={headingId}>
            <h2 id={headingId} className="ap-h2">{t(`EquipmentCategory_${group.category}`)}</h2>
            <ul className="eq-list">
              {group.items.map((item) => (
                <li key={item.id} className="eq-item">
                  {item.imageUrl && (
                    <div className="eq-img">
                      <img src={item.imageUrl} alt="" loading="lazy" onError={(event) => { event.currentTarget.parentElement.hidden = true; }} />
                    </div>
                  )}
                  <span className="ap-tag eq-badge" aria-hidden="true">{t('Equipment_Page_Badge')}</span>
                  <h3 className="ap-h3">{item.name}</h3>
                  <p className="ap-muted">{item.description}</p>
                  <a className="ap-btn ap-btn-line ap-btn-sm eq-link" href={item.affiliateUrl} target="_blank" rel="sponsored noopener noreferrer">
                    {t('Equipment_Page_ViewProduct')}
                    <ExternalIcon />
                    <span className="ap-sr"> {t('Equipment_Page_LinkHint', item.name)}</span>
                  </a>
                </li>
              ))}
            </ul>
          </section>
        );
      })}
      <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={page.list.totalCount} shown={items.length} onChange={page.setPage} />
    </div>
  );
}
