// Formulaire d'une journée d'habitudes.
import { useState } from 'react';
import { Link, useNavigate, useParams, useSearchParams } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import LoadError from '../../components/LoadError.jsx';
import { loadEntriesForForm } from '../entries/loadEntries.js';
import { usePageData } from '../../lib/usePageData.js';
import { errorMessages } from '../../lib/apiErrors.js';
import { longDate, parseDate } from '../../format.js';
import { HABIT_LIMITS, habitBody, habitForm, requestedDate, sameDay, validateHabit } from '../entries/entries.js';
import { BackLink, collectErrors, DeleteConfirm, ErrorSummary, Field, NumberInput, RatingGroup, TextArea, described } from '../entries/EntryFields.jsx';

const FIELDS = {
  date: 'hf-date',
  caffeineLastTime: 'hf-caf',
  screenMinutesBeforeBed: 'hf-scr',
  alcoholDrinks: 'hf-alc',
  exerciseMinutes: 'hf-ex',
  napMinutes: 'hf-nap',
  stressLevel: 'hf-stress',
  notes: 'hf-notes'
};
const NO_ERRORS = { byField: {}, general: [] };

export default function HabitFormPage() {
  const { t } = useTexts();
  const { id } = useParams();
  const page = usePageData(() => loadEntriesForForm('/api/habit-entries', id), [id]);
  const back = <BackLink to="/habitudes">{t('HabitForm_Back')}</BackLink>;

  if (page.error) return <div className="ap-main ap-narrow">{back}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main ap-narrow" aria-busy="true">{back}<p className="ap-muted" role="status">{t('App_Loading')}</p></div>;

  const entry = id ? page.data.find((item) => item.id === id) : null;
  if (id && !entry) {
    return (
      <div className="ap-main ap-narrow">
        {back}
        <h1 className="ap-h1" style={{ marginTop: 8 }}>{t('HabitForm_NotFound')}</h1>
        <p className="ap-sub">{t('HabitForm_NotFoundText')}</p>
      </div>
    );
  }
  return <HabitForm key={id ?? 'new'} entries={page.data} entry={entry} back={back} />;
}

function HabitForm({ entries, entry, back }) {
  const { t, language } = useTexts();
  const navigate = useNavigate();
  const [searchParams] = useSearchParams();
  const fromDashboard = searchParams.has('date');
  const [form, setForm] = useState(() => habitForm(entry, requestedDate(searchParams)));
  const [errors, setErrors] = useState(NO_ERRORS);
  const [busy, setBusy] = useState(false);
  const [deleting, setDeleting] = useState(null);

  const labels = {
    date: t('HabitForm_Date'),
    caffeineLastTime: t('HabitForm_Caffeine'),
    screenMinutesBeforeBed: t('Habit_Screen'),
    alcoholDrinks: t('Habit_Alcohol'),
    exerciseMinutes: t('Habit_Exercise'),
    napMinutes: t('Habit_Nap'),
    stressLevel: t('HabitForm_Stress'),
    notes: t('HabitForm_Notes')
  };
  const err = errors.byField;
  const duplicate = form.date ? sameDay(entries, form.date, entry?.id) : null;
  const dateError = err.date ?? (duplicate ? t('HabitEntry_Date_Duplicate') : undefined);
  const day = (iso) => longDate(parseDate(iso), language);

  const set = (name) => (event) => {
    setForm({ ...form, [name]: event.target.value });
    if (err[name]) setErrors({ ...errors, byField: { ...err, [name]: undefined } });
  };

  async function submit(event) {
    event.preventDefault();
    const clientErrors = validateHabit(form, entries, entry?.id);
    if (Object.keys(clientErrors).length > 0) {
      setErrors(collectErrors(clientErrors, null, FIELDS, t));
      return;
    }
    setBusy(true);
    try {
      const saved = await apiFetch(entry ? `/api/habit-entries/${entry.id}` : '/api/habit-entries', {
        method: entry ? 'PUT' : 'POST',
        body: habitBody(form)
      });
      if (fromDashboard) navigate('/tableau-de-bord');
      else navigate('/habitudes', { state: { notice: t('Habits_Saved', day(saved.date), saved.habitScore) } });
    } catch (failure) {
      setErrors(collectErrors({}, failure, FIELDS, t));
      setBusy(false);
    }
  }

  async function remove() {
    setDeleting({ busy: true, error: null });
    try {
      await apiFetch(`/api/habit-entries/${entry.id}`, { method: 'DELETE' });
      navigate('/habitudes', { state: { notice: t('Habits_Deleted', day(entry.date)) } });
    } catch (failure) {
      setDeleting({ busy: false, error: errorMessages(failure)[0] ?? t('Entry_DeleteFailed') });
    }
  }

  const number = (field, unit, hint) => (
    <Field id={FIELDS[field]} label={labels[field]} unit={unit} hint={hint} error={err[field]}>
      <NumberInput id={FIELDS[field]} value={form[field]} onChange={set(field)} min={HABIT_LIMITS[field][0]} max={HABIT_LIMITS[field][1]} error={err[field]} hint={hint} />
    </Field>
  );

  return (
    <div className="ap-main ap-narrow">
      {back}
      <h1 className="ap-h1" style={{ marginTop: 8 }}>{entry ? t('HabitForm_TitleEdit', day(entry.date)) : t('Habits_Add')}</h1>
      <ErrorSummary title={t('HabitForm_ErrorSummary')} errors={errors} fields={FIELDS} labels={labels} />

      <form className="ap-form ap-card" style={{ marginTop: 32 }} noValidate onSubmit={submit}>
        <Field
          id="hf-date"
          label={labels.date}
          hint={t('HabitForm_DateHelp')}
          error={dateError}
          errorAction={duplicate && <Link to={`/habitudes/${duplicate.id}`} style={{ color: 'inherit' }}>{t('HabitForm_DuplicateEdit')}</Link>}
        >
          <input {...described('hf-date', dateError, true)} className="ap-input" type="date" value={form.date} onChange={set('date')} />
        </Field>

        <hr className="ap-sep" />
        <fieldset className="fs">
          <legend className="ap-h2">{t('HabitForm_Evening')}</legend>
          {number('caffeineLastTime', t('HabitForm_HoursBeforeBed'), t('HabitForm_CaffeineHelp'))}
          <div className="ap-grid2" style={{ gap: 20 }}>
            {number('screenMinutesBeforeBed', t('HabitForm_UnitMinutes'))}
            {number('alcoholDrinks', t('HabitForm_UnitDrinks'))}
          </div>
        </fieldset>

        <hr className="ap-sep" />
        <fieldset className="fs">
          <legend className="ap-h2">{t('HabitForm_Day')}</legend>
          <div className="ap-grid2" style={{ gap: 20 }}>
            {number('exerciseMinutes', t('HabitForm_UnitMinutes'))}
            {number('napMinutes', t('HabitForm_UnitMinutes'))}
          </div>
          <RatingGroup id="hf-stress" name="stress" legend={labels.stressLevel} value={form.stressLevel} onChange={set('stressLevel')} low={t('HabitForm_StressLow')} high={t('HabitForm_StressHigh')} error={err.stressLevel} />
        </fieldset>

        <hr className="ap-sep" />
        <Field id="hf-notes" label={labels.notes} unit={t('Entry_Optional')} error={err.notes}>
          <TextArea id="hf-notes" value={form.notes} onChange={set('notes')} max={1000} error={err.notes} />
        </Field>

        <div className="ap-row">
          <button type="submit" className="ap-btn ap-btn-main" disabled={busy}>
            {busy ? t('Entry_Saving') : t(entry ? 'Entry_SaveChanges' : 'HabitForm_Save')}
          </button>
          <Link to={fromDashboard ? '/tableau-de-bord' : '/habitudes'} className="ap-link">{t('Entry_Cancel')}</Link>
          {entry && !deleting && (
            <button type="button" className="ap-link ap-link-danger entry-delete" onClick={() => setDeleting({ busy: false, error: null })}>
              {t('HabitForm_Delete')}
            </button>
          )}
        </div>
      </form>

      {entry && deleting && (
        <DeleteConfirm
          title={t('HabitDelete_Title', day(entry.date))}
          text={t('HabitDelete_Text')}
          confirmLabel={t('HabitForm_Delete')}
          keepLabel={t('HabitDelete_Keep')}
          busy={deleting.busy}
          error={deleting.error}
          onConfirm={remove}
          onKeep={() => setDeleting(null)}
        />
      )}
    </div>
  );
}
