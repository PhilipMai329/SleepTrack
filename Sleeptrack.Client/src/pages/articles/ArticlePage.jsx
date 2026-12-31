// Page d'un article.
import { Link, useParams } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import LoadError from '../../components/LoadError.jsx';
import { usePageData } from '../../lib/usePageData.js';
import { apiDate, fullDate } from '../../format.js';
import { isPublished, paragraphs, splitTags } from './articles.js';
import { TagLinks } from './ArticlesPage.jsx';

function BackLink() {
  const { t } = useTexts();
  return (
    <Link className="ap-back" to="/articles">
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
        <path d="M15 18l-6-6 6-6" />
      </svg>
      {t('Articles_Back')}
    </Link>
  );
}

export async function loadArticleBySlug(slug) {
  try {
    const article = await apiFetch(`/api/articles/slug/${encodeURIComponent(slug)}`);
    if (article && isPublished(article)) return article;
  } catch (error) {
    if (![400, 404].includes(error.status)) throw error;
  }
  return { missing: true };
}

export default function ArticlePage() {
  const { slug } = useParams();
  const { t, language } = useTexts();
  const page = usePageData(() => loadArticleBySlug(slug));

  if (page.error) return <div className="ap-main ap-narrow"><BackLink /><LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main ap-narrow" aria-busy="true"><BackLink /></div>;

  const article = page.data;
  if (article.missing) {
    return (
      <div className="ap-main ap-narrow">
        <BackLink />
        <h1 className="ap-h1 ar-detail-title">{t('Article_NotFound_Title')}</h1>
        <div className="ap-empty" style={{ marginTop: 24 }}>
          <p>{t('Article_NotFound')}</p>
          <Link to="/articles" className="ap-btn ap-btn-line ap-btn-sm">{t('Articles_Back')}</Link>
        </div>
      </div>
    );
  }

  const date = article.publishedAt && apiDate(article.publishedAt);
  return (
    <div className="ap-main ap-narrow">
      <BackLink />
      <article aria-labelledby="article-title">
        <div className="ar-meta ar-detail-meta">
          <span className="ap-tag">{t(`ArticleType_${article.type}`)}</span>
          {date && <time dateTime={article.publishedAt.slice(0, 10)}>{t('Article_PublishedOn', fullDate(date, language))}</time>}
        </div>
        <h1 id="article-title" className="ap-h1 ar-detail-title">{article.title}</h1>
        {article.summary && <p className="ar-lead">{article.summary}</p>}
        {article.coverImageUrl && (
          <div className="ar-cover ar-detail-cover">
            <img src={article.coverImageUrl} alt="" width="1200" height="675" onError={(event) => { event.currentTarget.parentElement.hidden = true; }} />
          </div>
        )}
        <div className="ar-article">
          {paragraphs(article.body).map((paragraph, index) => (
            <p key={index}>{paragraph}</p>
          ))}
        </div>
        <div className="ar-detail-tags">
          <TagLinks tags={splitTags(article.tags)} />
        </div>
      </article>
      <hr className="ap-sep ar-detail-sep" />
      <p className="ap-muted ap-small ar-notice-detail">{t('Articles_Notice')}</p>
    </div>
  );
}
