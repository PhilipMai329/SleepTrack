// Liste des articles.
import { Link } from 'react-router';
import { useAuth } from '../../auth/AuthContext.jsx';
import { useTexts } from '../../i18n/TextsContext.jsx';
import LoadError from '../../components/LoadError.jsx';
import Pagination from '../../components/Pagination.jsx';
import ListFilters from '../../components/ListFilters.jsx';
import { usePagedList } from '../../lib/usePagedList.js';
import { options } from '../../lib/listFilters.js';
import { hasFilters, PAGE_SIZE } from '../../lib/listQuery.js';
import { apiDate, fullDate, isSingular } from '../../format.js';
import { ARTICLE_TYPES, splitTags } from './articles.js';

export function TagLinks({ tags }) {
  const { t } = useTexts();
  if (tags.length === 0) return null;
  return (
    <div className="ar-tags" aria-label={t('Articles_TagsLabel')}>
      {tags.map((tag) => (
        <Link key={tag} to={`/articles?tag=${encodeURIComponent(tag)}`}>{tag}</Link>
      ))}
    </div>
  );
}

export const ARTICLE_FILTERS = [
  { name: 'type', api: 'type', type: 'select', label: 'Articles_TypeLabel', allLabel: 'Articles_AllTypes',
    options: options(ARTICLE_TYPES, (type) => `ArticleType_${type}`) },
  { name: 'titre', api: 'title', type: 'text', label: 'Filters_Title' },
  { name: 'tag', api: 'tag', type: 'text', label: 'Articles_TagLabel', maxLength: 100 }
];

export default function ArticlesPage() {
  const { t, language } = useTexts();
  const { user } = useAuth();
  const page = usePagedList('/api/articles', ARTICLE_FILTERS);

  const title = <h1 className="ap-h1">{t('Articles_Title')}</h1>;
  if (page.error) return <div className="ap-main">{title}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main" aria-busy="true">{title}</div>;

  const articles = page.list.items;
  const total = page.list.totalCount;
  const filtered = hasFilters(page.values);
  const count = t(isSingular(total, language) ? 'Articles_Count_One' : 'Articles_Count_Other', total);

  return (
    <div className="ap-main">
      <div className="ap-top">
        <div>
          {title}
          <p className="ap-sub">{t('Articles_Intro')}</p>
        </div>
        {user?.role === 'Administrateur' && (
          <Link to="/admin/articles" className="ap-btn ap-btn-line ap-btn-sm">{t('Articles_Manage')}</Link>
        )}
      </div>

      {total === 0 && !filtered ? (
        <div className="ap-empty">
          <p>{t('Articles_EmptyAll')}</p>
          <Link to="/equipement" className="ap-btn ap-btn-line ap-btn-sm">{t('Articles_SeeEquipment')}</Link>
        </div>
      ) : (
        <>
          <ListFilters key={JSON.stringify(page.values)} filters={ARTICLE_FILTERS} values={page.values}
            onApply={page.setFilters} label={t('Articles_FilterLabel')} />

          <p className="ap-muted ar-count" role="status">
            <strong>{count}</strong>
            {page.values.type && ` · ${t('Articles_FilterType', t(`ArticleType_${page.values.type}`))}`}
            {page.values.tag && ` · ${t('Articles_FilterTag', page.values.tag)}`}
          </p>

          {articles.length === 0 ? (
            <div className="ap-empty">
              <p>{t('Filters_NoResults')}</p>
              <Link to="/articles" className="ap-btn ap-btn-line ap-btn-sm">{t('Articles_ShowAll')}</Link>
            </div>
          ) : (
            <ul className="ar-grid">
              {articles.map((article) => (
                <li key={article.id}>
                  <ArticleCard article={article} />
                </li>
              ))}
            </ul>
          )}
          <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={total} shown={articles.length} onChange={page.setPage} />
        </>
      )}

      <p className="ap-muted ap-small ar-notice-list">{t('Articles_Notice')}</p>
    </div>
  );
}

function ArticleCard({ article }) {
  const { t, language } = useTexts();
  const date = article.publishedAt && apiDate(article.publishedAt);
  return (
    <article className="ar-card">
      {article.coverImageUrl && (
        <div className="ar-cover">
          <img src={article.coverImageUrl} alt="" loading="lazy" width="720" height="405" onError={(event) => { event.currentTarget.parentElement.hidden = true; }} />
        </div>
      )}
      <div className="ar-body">
        <div className="ar-meta">
          <span className="ap-tag">{t(`ArticleType_${article.type}`)}</span>
          {date && <time dateTime={article.publishedAt.slice(0, 10)}>{fullDate(date, language)}</time>}
        </div>
        <h2 className="ap-h3">
          <Link className="ar-title" to={`/articles/${encodeURIComponent(article.slug)}`}>{article.title}</Link>
        </h2>
        {article.summary && <p className="ap-muted ar-summary">{article.summary}</p>}
        <TagLinks tags={splitTags(article.tags)} />
      </div>
    </article>
  );
}
