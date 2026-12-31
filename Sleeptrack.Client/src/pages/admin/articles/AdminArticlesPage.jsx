// Liste des articles.
import { Link, useLocation } from 'react-router';
import { useTexts } from '../../../i18n/TextsContext.jsx';
import LoadError from '../../../components/LoadError.jsx';
import StatusAlert from '../../../components/StatusAlert.jsx';
import Pagination from '../../../components/Pagination.jsx';
import ListFilters from '../../../components/ListFilters.jsx';
import { usePagedList } from '../../../lib/usePagedList.js';
import { options } from '../../../lib/listFilters.js';
import { hasFilters, PAGE_SIZE } from '../../../lib/listQuery.js';
import { AddButton } from '../../entries/EntryFields.jsx';
import { ARTICLE_TYPES, isScheduled } from '../admin.js';
import { Loading } from '../AdminUi.jsx';
import { utcDateTime } from './articleFormat.js';

export const ADMIN_ARTICLE_FILTERS = [
  { name: 'type', api: 'type', type: 'select', label: 'AdminArticles_Field_Type', allLabel: 'AdminArticles_AllTypes',
    options: options(ARTICLE_TYPES, (type) => `ArticleType_${type}`) },
  { name: 'titre', api: 'title', type: 'text', label: 'Filters_Title' },
  { name: 'etat', api: 'status', type: 'select', label: 'AdminArticles_Col_State',
    options: [{ value: 'Published', label: 'AdminArticles_Published' }, { value: 'Scheduled', label: 'AdminArticles_Scheduled' }] }
];

export default function AdminArticlesPage() {
  const { t, language } = useTexts();
  const location = useLocation();
  const page = usePagedList('/api/admin/articles', ADMIN_ARTICLE_FILTERS);

  const title = <h1 className="ap-h1">{t('AdminArticles_Title')}</h1>;
  if (page.error) return <div className="ap-main">{title}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <Loading>{title}</Loading>;

  const articles = page.list.items;
  const filtered = hasFilters(page.values);
  const empty = page.list.totalCount === 0 && !filtered;
  const notice = location.state?.notice;

  return (
    <div className="ap-main">
      <div className="ap-top">
        {title}
        <div className="ap-row">
          <Link to="/articles" className="ap-link">{t('Admin_SeePublicPage')}</Link>
          <AddButton to="/admin/articles/nouveau">{t('AdminArticles_Add')}</AddButton>
        </div>
      </div>
      {notice && <StatusAlert kind="ok" style={{ marginBottom: 24 }}>{notice}</StatusAlert>}

      {!empty && (
        <ListFilters key={JSON.stringify(page.values)} filters={ADMIN_ARTICLE_FILTERS} values={page.values} onApply={page.setFilters} />
      )}

      {empty ? (
        <div className="ap-empty">
          <p>{t('AdminArticles_Empty')}</p>
          <Link to="/admin/articles/nouveau" className="ap-btn ap-btn-main">{t('AdminArticles_Add')}</Link>
        </div>
      ) : articles.length === 0 ? (
        <div className="ap-empty">
          <p>{t('Filters_NoResults')}</p>
          <div className="ap-row">
            <button type="button" className="ap-btn ap-btn-line ap-btn-sm" onClick={() => page.setFilters({})}>{t('AdminArticles_ShowAll')}</button>
            <Link to="/admin/articles/nouveau" className="ap-link">{t('AdminArticles_Add')}</Link>
          </div>
        </div>
      ) : (
        <div className="ap-tablebox">
          <table className="ap-table admin-table">
            <thead>
              <tr>
                <th scope="col">{t('AdminArticles_Col_Title')}</th>
                <th scope="col">{t('AdminArticles_Col_Type')}</th>
                <th scope="col">{t('AdminArticles_Col_Published')}</th>
                <th scope="col">{t('AdminArticles_Col_State')}</th>
                <th scope="col"><span className="ap-sr">{t('Admin_Col_Actions')}</span></th>
              </tr>
            </thead>
            <tbody>
              {articles.map((article) => {
                const scheduled = isScheduled(article);
                return (
                  <tr key={article.id}>
                    <td>
                      <Link className="row-link" to={`/admin/articles/${article.id}`} style={{ display: 'inline-block', maxWidth: 380, whiteSpace: 'normal' }}>{article.title}</Link>
                    </td>
                    <td data-label={t('AdminArticles_Col_Type')}>{t(`ArticleType_${article.type}`)}</td>
                    <td data-label={t('AdminArticles_Col_Published')}>{utcDateTime(article.publishedAt, language, 'short', t)}</td>
                    <td data-label={t('AdminArticles_Col_State')}>
                      <span className={`ap-tag ${scheduled ? 'ap-tag-info' : 'ap-tag-ok'}`}>{t(scheduled ? 'AdminArticles_Scheduled' : 'AdminArticles_Published')}</span>
                    </td>
                    <td data-label={t('Admin_Col_Actions')}>
                      <Link to={`/admin/articles/${article.id}/modifier`} className="ap-link" style={{ minHeight: 32 }}>
                        {t('Admin_Edit')}<span className="ap-sr"> {article.title}</span>
                      </Link>
                    </td>
                  </tr>
                );
              })}
            </tbody>
          </table>
        </div>
      )}
      <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={page.list.totalCount} shown={articles.length} onChange={page.setPage} />
    </div>
  );
}
