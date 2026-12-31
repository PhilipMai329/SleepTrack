// Détail d'un article.
import { Link, useLocation, useParams } from 'react-router';
import { apiFetch } from '../../../api/client.js';
import { useTexts } from '../../../i18n/TextsContext.jsx';
import LoadError from '../../../components/LoadError.jsx';
import StatusAlert from '../../../components/StatusAlert.jsx';
import { usePageData } from '../../../lib/usePageData.js';
import { BackLink } from '../../entries/EntryFields.jsx';
import { isScheduled } from '../admin.js';
import { ExternalLink, Icon, Loading, NotFound } from '../AdminUi.jsx';
import { utcDateTime } from './articleFormat.js';

export async function loadArticle(id) {
  try {
    return await apiFetch(`/api/articles/${id}`);
  } catch (error) {
    if (error.status === 404) return null;
    throw error;
  }
}

export default function AdminArticleDetailPage() {
  const { t, language } = useTexts();
  const { id } = useParams();
  const location = useLocation();
  const page = usePageData(async () => {
    const [article, admins] = await Promise.all([loadArticle(id), apiFetch('/api/admin/users?role=Administrateur&pageSize=100')]);
    return article && { article, users: admins.items };
  });
  const back = <BackLink to="/admin/articles">{t('AdminArticles_Back')}</BackLink>;

  if (page.error) return <div className="ap-main ap-narrow">{back}<LoadError onRetry={page.reload} /></div>;
  if (page.loading) return <Loading className="ap-main ap-narrow">{back}</Loading>;
  if (!page.data) return <NotFound back={back} />;

  const { article, users } = page.data;
  const scheduled = isScheduled(article);
  const author = users.find((user) => user.id === article.authorUserId)?.email;
  const tags = article.tags ? article.tags.split(',').join(', ') : null;

  return (
    <div className="ap-main ap-narrow">
      {back}
      {location.state?.notice && <StatusAlert kind="ok" style={{ marginTop: 8 }}>{location.state.notice}</StatusAlert>}
      <div className="ap-top ad-title">
        <div>
          <div className="ap-row" style={{ gap: 8 }}>
            <span className={`ap-tag ${scheduled ? 'ap-tag-info' : 'ap-tag-ok'}`}>{t(scheduled ? 'AdminArticles_Scheduled' : 'AdminArticles_Published')}</span>
            <span className="ap-tag">{t(`ArticleType_${article.type}`)}</span>
          </div>
          <h1 className="ap-h1 ad-h1-tag">{article.title}</h1>
        </div>
        <div className="ap-row">
          {!scheduled && <Link to={`/articles/${article.slug}`} className="ap-link">{t('Admin_SeePublicPage')}</Link>}
          <Link to={`/admin/articles/${article.id}/modifier`} className="ap-btn ap-btn-line">{t('AdminArticles_EditButton')}</Link>
        </div>
      </div>
      <div className="ap-card">
        <dl className="ap-dl">
          <dt>{t('AdminArticles_Field_Link')}</dt>
          <dd className="ad-wrap">/articles/{article.slug}</dd>
          <dt>{t('AdminArticles_Col_Published')}</dt>
          <dd>{utcDateTime(article.publishedAt, language, 'long', t)}</dd>
          <dt>{t('AdminArticles_Field_Author')}</dt>
          <dd className="ad-wrap">{author ?? <span className="ap-muted">{t('AdminArticles_AuthorDeleted')}</span>}</dd>
          <dt>{t('AdminArticles_Field_TagsShort')}</dt>
          <dd>{tags ?? <span className="ap-muted">{t('Admin_None')}</span>}</dd>
          <dt>{t('AdminArticles_Field_Summary')}</dt>
          <dd className="ad-wrap">{article.summary ?? <span className="ap-muted">{t('Admin_None')}</span>}</dd>
          <dt>{t('AdminArticles_Field_CoverShort')}</dt>
          <dd className="ad-wrap">
            {article.coverImageUrl ? <ExternalLink href={article.coverImageUrl}>{article.coverImageUrl}</ExternalLink> : <span className="ap-muted">{t('Admin_None')}</span>}
          </dd>
          <dt>{t('AdminArticles_Field_Body')}</dt>
          <dd className="ad-body">{article.body}</dd>
        </dl>
      </div>
      <div className="ad-del">
        <Link to={`/admin/articles/${article.id}/supprimer`} className="ap-link ap-link-danger">
          <Icon name="trash" size={18} />&nbsp;{t('AdminArticles_Delete')}
        </Link>
      </div>
    </div>
  );
}
