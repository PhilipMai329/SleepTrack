// Formulaire d'un article.
import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { apiFetch } from '../../../api/client.js';
import { useTexts } from '../../../i18n/TextsContext.jsx';
import LoadError from '../../../components/LoadError.jsx';
import { usePageData } from '../../../lib/usePageData.js';
import { BackLink, described, Field } from '../../entries/EntryFields.jsx';
import { ARTICLE_TYPES, articleBody, articleForm, slugFromTitle, validateArticle } from '../admin.js';
import { formErrors, FormErrorAlert, Loading, NotFound, Select } from '../AdminUi.jsx';
import { loadArticle } from './AdminArticleDetailPage.jsx';

const FIELDS = ['title', 'type', 'publishedAt', 'summary', 'body', 'tags', 'coverImageUrl'];
const NO_ERRORS = { byField: {}, general: [] };

export default function AdminArticleFormPage() {
  const { t } = useTexts();
  const { id } = useParams();
  const page = usePageData(() => (id ? loadArticle(id) : Promise.resolve(null)));
  const back = <BackLink to={id ? `/admin/articles/${id}` : '/admin/articles'}>{t(id ? 'AdminArticles_BackToItem' : 'AdminArticles_Back')}</BackLink>;

  if (page.error) return <div className="ap-main ap-narrow">{back}<LoadError onRetry={page.reload} /></div>;
  if (page.loading) return <Loading className="ap-main ap-narrow">{back}</Loading>;
  if (id && !page.data) return <NotFound back={back} />;
  return <ArticleForm key={id ?? 'new'} article={page.data} back={back} />;
}

function ArticleForm({ article, back }) {
  const { t } = useTexts();
  const navigate = useNavigate();
  const [form, setForm] = useState(() => articleForm(article));
  const [errors, setErrors] = useState(NO_ERRORS);
  const [busy, setBusy] = useState(false);
  const err = errors.byField;

  const set = (name) => (event) => {
    setForm({ ...form, [name]: event.target.value });
    if (err[name]) setErrors({ ...errors, byField: { ...err, [name]: undefined } });
  };

  const link = `/articles/${article ? article.slug : slugFromTitle(form.title)}`;
  const titleHint = article
    ? t('AdminArticles_Field_TitleHelpEdit', link)
    : form.title.trim() ? t('AdminArticles_Field_TitleHelp', link) : t('AdminArticles_Field_TitleHelp', '/articles/…');

  async function submit(event) {
    event.preventDefault();
    const clientErrors = validateArticle(form);
    if (Object.keys(clientErrors).length > 0) {
      setErrors(formErrors(clientErrors, null, FIELDS, t));
      return;
    }
    setBusy(true);
    try {
      const body = articleBody(form);
      if (article) {
        await apiFetch(`/api/articles/${article.id}`, { method: 'PUT', body });
        navigate(`/admin/articles/${article.id}`, { state: { notice: t('AdminArticles_Saved', body.title) } });
      } else {
        const created = await apiFetch('/api/articles', { method: 'POST', body });
        navigate(`/admin/articles/${created.id}`, { state: { notice: t('AdminArticles_Added', body.title) } });
      }
    } catch (failure) {
      setErrors(formErrors({}, failure, FIELDS, t));
      setBusy(false);
    }
  }

  return (
    <div className="ap-main ap-narrow">
      {back}
      <h1 className="ap-h1 ad-title">{t(article ? 'AdminArticles_EditTitle' : 'AdminArticles_Add')}</h1>
      <FormErrorAlert title={t('AdminArticles_NotSaved')} errors={errors} />

      <form className="ap-form ap-card ad-form" noValidate onSubmit={submit}>
        <Field id="af-title" label={t('AdminArticles_Field_Title')} hint={titleHint} error={err.title}>
          <input {...described('af-title', err.title, true)} className="ap-input" value={form.title} maxLength={200} onChange={set('title')} />
        </Field>
        <div className="ap-grid2 ad-grid">
          <Field id="af-type" label={t('AdminArticles_Field_Type')} error={err.type}>
            <Select id="af-type" value={form.type} onChange={set('type')} error={err.type}>
              <option value="">{t('AdminArticles_ChooseType')}</option>
              {ARTICLE_TYPES.map((type) => <option key={type} value={type}>{t(`ArticleType_${type}`)}</option>)}
            </Select>
          </Field>
          <Field id="af-date" label={t('AdminArticles_Field_Date')} hint={t('AdminArticles_Field_DateHelp')} error={err.publishedAt}>
            <input {...described('af-date', err.publishedAt, true)} className="ap-input" type="datetime-local" value={form.publishedAt} onChange={set('publishedAt')} />
          </Field>
        </div>
        <Field id="af-sum" label={`${t('AdminArticles_Field_Summary')} ${t('Admin_Optional')}`} hint={t('AdminArticles_Field_SummaryHelp', form.summary.length)} error={err.summary}>
          <textarea {...described('af-sum', err.summary, true)} className="ap-input" rows={2} maxLength={500} value={form.summary} onChange={set('summary')} />
        </Field>
        <Field id="af-body" label={t('AdminArticles_Field_Body')} hint={t('AdminArticles_Field_BodyHelp', form.body.length)} error={err.body}>
          <textarea {...described('af-body', err.body, true)} className="ap-input" rows={8} maxLength={4000} value={form.body} onChange={set('body')} />
        </Field>
        <div className="ap-grid2 ad-grid">
          <Field id="af-tags" label={t('AdminArticles_Field_Tags')} error={err.tags}>
            <input {...described('af-tags', err.tags)} className="ap-input" placeholder={t('AdminArticles_Field_TagsPlaceholder')} maxLength={300} value={form.tags} onChange={set('tags')} />
          </Field>
          <Field id="af-img" label={`${t('AdminArticles_Field_Cover')} ${t('Admin_Optional')}`} error={err.coverImageUrl}>
            <input {...described('af-img', err.coverImageUrl)} className="ap-input" type="url" placeholder="https://" value={form.coverImageUrl} onChange={set('coverImageUrl')} />
          </Field>
        </div>
        <div className="ap-row">
          <button type="submit" className="ap-btn ap-btn-main" disabled={busy}>
            {busy ? t('Admin_Saving') : t(article ? 'Admin_SaveChanges' : 'AdminArticles_Publish')}
          </button>
          <Link to={article ? `/admin/articles/${article.id}` : '/admin/articles'} className="ap-link">{t('Admin_Cancel')}</Link>
          {article && (
            <Link to={`/admin/articles/${article.id}/supprimer`} className="ap-link ap-link-danger" style={{ marginLeft: 'auto' }}>{t('AdminArticles_Delete')}</Link>
          )}
        </div>
      </form>
    </div>
  );
}
