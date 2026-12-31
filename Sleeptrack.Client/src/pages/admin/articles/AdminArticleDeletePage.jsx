// Suppression d'un article.
import { useParams } from 'react-router';
import { useTexts } from '../../../i18n/TextsContext.jsx';
import LoadError from '../../../components/LoadError.jsx';
import { usePageData } from '../../../lib/usePageData.js';
import { BackLink } from '../../entries/EntryFields.jsx';
import { Loading, NotFound } from '../AdminUi.jsx';
import AdminDeletePage from '../AdminDeletePage.jsx';
import { loadArticle } from './AdminArticleDetailPage.jsx';
import { utcDay } from './articleFormat.js';

export default function AdminArticleDeletePage() {
  const { t, language } = useTexts();
  const { id } = useParams();
  const page = usePageData(() => loadArticle(id));
  const back = <BackLink to={`/admin/articles/${id}`}>{t('AdminArticles_BackToItem')}</BackLink>;

  if (page.error) return <div className="ap-main ap-tight">{back}<LoadError onRetry={page.reload} /></div>;
  if (page.loading) return <Loading className="ap-main ap-tight">{back}</Loading>;
  if (!page.data) return <NotFound back={<BackLink to="/admin/articles">{t('AdminArticles_Back')}</BackLink>} />;

  const article = page.data;
  return (
    <AdminDeletePage
      back={back}
      backTo={`/admin/articles/${id}`}
      title={t('AdminArticles_DeleteTitle', article.title)}
      text={t('AdminArticles_DeleteText', `/articles/${article.slug}`)}
      summary={[
        [t('AdminArticles_Col_Type'), t(`ArticleType_${article.type}`)],
        [t('AdminArticles_PublishedOn'), utcDay(article.publishedAt, language)]
      ]}
      deleteUrl={`/api/articles/${id}`}
      confirmLabel={t('AdminArticles_Delete')}
      keepLabel={t('AdminArticles_Keep')}
      doneTo="/admin/articles"
      doneNotice={t('AdminArticles_Deleted', article.title)}
    />
  );
}
