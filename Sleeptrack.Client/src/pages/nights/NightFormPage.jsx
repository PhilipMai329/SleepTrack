// Formulaire d'une nuit.
import { useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import LoadError from '../../components/LoadError.jsx';
import { loadEntriesForForm } from '../entries/loadEntries.js';
import { usePageData } from '../../lib/usePageData.js';
import { errorMessages } from '../../lib/apiErrors.js';
import { nightRange } from '../../format.js';
import { NIGHT_LIMITS, nightBody, nightForm, requestedDate, sameDay, validateNight } from '../entries/entries.js';
import { BackLink, collectErrors, DeleteConfirm, ErrorSummary, Field, NumberInput, RatingGroup, TextArea, described } from '../entries/EntryFields.jsx';

const FIELDS = {
  date: 'nf-date',
  bedTime: 'nf-bed',
  wakeTime: 'nf-wake',
  sleepOnsetMinutes: 'nf-onset',
  awakenings: 'nf-awake',
  qualityRating: 'nf-quality',
  refreshmentRating: 'nf-rest',
  notes: 'nf-notes',
  dreamJournal: 'nf-dream'
};
const NO_ERRORS = { byField: {}, general: [] };

export default function NightFormPage() {
  const { t } = useTexts();
  const { id } = useParams();
  const page = usePageData(() => loadEntriesForForm('/api/sleep-entries', id), [id]);
  const back = <BackLink to="/nuits">{t('NightForm_Back')}</BackLink>;

  if (page.error) return <div className="ap-main ap-narrow">{back}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main ap-narrow" aria-busy="true">{back}<p className="ap-muted" role="status">{t('App_Loading')}</p></div>;

  const entry = id ? page.data.find((item) => item.id === id) : null;
  if (id && !entry) {
    return (
      <div className="ap-main ap-narrow">
        {back}
        <h1 className="ap-h1" style={{ marginTop: 8 }}>{t('NightForm_NotFound')}</h1>
        <p className="ap-sub">{t('NightForm_NotFoundText')}</p>
      </div>
    );
  }
  return <NightForm key={id ?? 'new'} entries={page.data} entry={entry} back={back} />;
}

function NightForm({ entries, entry, back }) {
  const { t, language } = useTexts();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const fromDashboard = searchParams.has('date');
  const last = entries[0] ?? null;
  const [form, setForm] = useState(() => nightForm(entry, requestedDate(searchParams), last));
  const [errors, setErrors] = useState(NO_ERRORS);
  const [busy, setBusy] = useState(false);
  const [deleting, setDeleting] = useState(null);

  const labels = {
    date: t('NightForm_Date'),
    bedTime: t('NightForm_BedTime'),
    wakeTime: t('NightForm_WakeTime'),
    sleepOnsetMinutes: t('NightForm_Onset'),
    awakenings: t('NightForm_Awakenings'),
    qualityRating: t('NightForm_Quality'),
    refreshmentRating: t('NightForm_Refreshment'),
    notes: t('NightForm_Notes'),
    dreamJournal: t('NightForm_Dream')
  };
  const err = errors.byField;
  const duplicate = form.date ? sameDay(entries, form.date, entry?.id) : null;
  const dateError = err.date ?? (duplicate ? t('SleepEntry_Date_Duplicate') : undefined);
  const timesFromLast = !entry && last && form.bed && form.wake;

  const set = (name, apiField = name) => (event) => {
    setForm({ ...form, [name]: event.target.value });
    if (err[apiField]) setErrors({ ...errors, byField: { ...err, [apiField]: undefined } });
  };

  async function submit(event) {
    event.preventDefault();
    const clientErrors = validateNight(form, entries, entry?.id);
    if (Object.keys(clientErrors).length > 0) {
      setErrors(collectErrors(clientErrors, null, FIELDS, t));
      return;
    }
    setBusy(true);
    try {
      const saved = await apiFetch(entry ? `/api/sleep-entries/${entry.id}` : '/api/sleep-entries', {
        method: entry ? 'PUT' : 'POST',
        body: nightBody(form)
      });
      if (fromDashboard) {
        navigate('/tableau-de-bord');
        return;
      }
      const score = await apiFetch(`/api/scores/${saved.date}`).catch(() => null);
      const notice = score ? t('Nights_Saved', nightRange(saved.date, language, t), score.totalScore) : t('Nights_SavedNoScore', nightRange(saved.date, language, t));
      navigate('/nuits', { state: { notice } });
    } catch (failure) {
      setErrors(collectErrors({}, failure, FIELDS, t));
      setBusy(false);
    }
  }

  async function remove() {
    setDeleting({ busy: true, error: null });
    try {
      await apiFetch(`/api/sleep-entries/${entry.id}`, { method: 'DELETE' });
      navigate('/nuits', { state: { notice: t('Nights_Deleted', nightRange(entry.date, language, t)) } });
    } catch (failure) {
      setDeleting({ busy: false, error: errorMessages(failure)[0] ?? t('Entry_DeleteFailed') });
    }
  }

  const dateHint = form.date ? `${nightRange(form.date, language, t)} · ${t('NightForm_DateHelp')}` : t('NightForm_DateHelp');

  return (
    <div className="ap-main ap-narrow">
      {back}
      <h1 className="ap-h1" style={{ marginTop: 8 }}>
        {entry ? nightRange(entry.date, language, t, 'NightForm_TitleEdit') : t('Nights_Add')}
      </h1>
      <ErrorSummary title={t('NightForm_ErrorSummary')} errors={errors} fields={FIELDS} labels={labels} />

      <form className="ap-form ap-card" style={{ marginTop: 32 }} noValidate onSubmit={submit}>
        <fieldset className="fs">
          <legend className="ap-h2">{t('NightForm_Schedule')}</legend>
          <Field id="nf-date" label={labels.date} hint={dateHint} error={dateError} errorAction={duplicate && <Link to={`/nuits/${duplicate.id}`} style={{ color: 'inherit' }}>{t('NightForm_DuplicateEdit')}</Link>}>
            <input {...described('nf-date', dateError, true)} className="ap-input" type="date" value={form.date} onChange={set('date')} />
          </Field>
          <div className="ap-grid2" style={{ gap: 20 }}>
            <Field id="nf-bed" label={labels.bedTime} error={err.bedTime}>
              <input {...described('nf-bed', err.bedTime)} aria-describedby={[timesFromLast && 'nf-times-hint', err.bedTime && 'nf-bed-error'].filter(Boolean).join(' ') || undefined} className="ap-input" type="time" value={form.bed} onChange={set('bed', 'bedTime')} />
            </Field>
            <Field id="nf-wake" label={labels.wakeTime} error={err.wakeTime}>
              <input {...described('nf-wake', err.wakeTime)} aria-describedby={[timesFromLast && 'nf-times-hint', err.wakeTime && 'nf-wake-error'].filter(Boolean).join(' ') || undefined} className="ap-input" type="time" value={form.wake} onChange={set('wake', 'wakeTime')} />
            </Field>
          </div>
          {timesFromLast && (
            <p id="nf-times-hint" className="ap-help" style={{ marginTop: -12 }}>{t('NightForm_TimesFromLast', nightRange(last.date, language, t))}</p>
          )}
          <div className="ap-grid2" style={{ gap: 20 }}>
            <Field id="nf-onset" label={labels.sleepOnsetMinutes} error={err.sleepOnsetMinutes}>
              <NumberInput id="nf-onset" value={form.sleepOnsetMinutes} onChange={set('sleepOnsetMinutes')} min={NIGHT_LIMITS.sleepOnsetMinutes[0]} max={NIGHT_LIMITS.sleepOnsetMinutes[1]} error={err.sleepOnsetMinutes} />
            </Field>
            <Field id="nf-awake" label={labels.awakenings} error={err.awakenings}>
              <NumberInput id="nf-awake" value={form.awakenings} onChange={set('awakenings')} min={NIGHT_LIMITS.awakenings[0]} max={NIGHT_LIMITS.awakenings[1]} error={err.awakenings} />
            </Field>
          </div>
        </fieldset>

        <hr className="ap-sep" />
        <fieldset className="fs">
          <legend className="ap-h2">{t('NightForm_Feeling')}</legend>
          <RatingGroup id="nf-quality" name="quality" legend={labels.qualityRating} value={form.qualityRating} onChange={set('qualityRating')} low={t('NightForm_QualityLow')} high={t('NightForm_QualityHigh')} error={err.qualityRating} />
          <RatingGroup id="nf-rest" name="rest" legend={labels.refreshmentRating} value={form.refreshmentRating} onChange={set('refreshmentRating')} low={t('NightForm_RefreshmentLow')} high={t('NightForm_RefreshmentHigh')} error={err.refreshmentRating} />
        </fieldset>

        <hr className="ap-sep" />
        <fieldset className="fs">
          <legend className="ap-h2">
            {t('NightForm_Comments')} <span className="ap-muted" style={{ fontSize: 16, fontWeight: 500 }}>({t('Entry_Optional')})</span>
          </legend>
          <Field id="nf-notes" label={labels.notes} error={err.notes}>
            <TextArea id="nf-notes" value={form.notes} onChange={set('notes')} max={1000} error={err.notes} />
          </Field>
          <Field id="nf-dream" label={labels.dreamJournal} error={err.dreamJournal}>
            <TextArea id="nf-dream" value={form.dreamJournal} onChange={set('dreamJournal')} max={4000} error={err.dreamJournal} />
          </Field>
        </fieldset>

        <div className="ap-row">
          <button type="submit" className="ap-btn ap-btn-main" disabled={busy}>
            {busy ? t('Entry_Saving') : t(entry ? 'Entry_SaveChanges' : 'NightForm_Save')}
          </button>
          <Link to={fromDashboard ? '/tableau-de-bord' : '/nuits'} className="ap-link">{t('Entry_Cancel')}</Link>
          {entry && !deleting && (
            <button type="button" className="ap-link ap-link-danger entry-delete" onClick={() => setDeleting({ busy: false, error: null })}>
              {t('NightForm_Delete')}
            </button>
          )}
        </div>
      </form>

      {entry && deleting && (
        <DeleteConfirm
          title={nightRange(entry.date, language, t, 'NightDelete_Title')}
          text={t('NightDelete_Text')}
          confirmLabel={t('NightForm_Delete')}
          keepLabel={t('NightDelete_Keep')}
          busy={deleting.busy}
          error={deleting.error}
          onConfirm={remove}
          onKeep={() => setDeleting(null)}
        />
      )}
    </div>
  );
}
