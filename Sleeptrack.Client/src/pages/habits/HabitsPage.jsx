// Liste des habitudes.
import { useState } from 'react';
import { Link, useLocation } from 'react-router';
import Pagination from '../../components/Pagination.jsx';
import ListFilters from '../../components/ListFilters.jsx';
import { usePagedList } from '../../lib/usePagedList.js';
import { DATE_RANGE } from '../../lib/listFilters.js';
import { hasFilters, PAGE_SIZE } from '../../lib/listQuery.js';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import LoadError from '../../components/LoadError.jsx';
import ConfirmDialog from '../../components/ConfirmDialog.jsx';
import { errorMessages } from '../../lib/apiErrors.js';
import { monthName, parseDate, toIsoDate, weekdayShortDate } from '../../format.js';
import { AddButton } from '../entries/EntryFields.jsx';

export default function HabitsPage() {
  const { t, language } = useTexts();
  const location = useLocation();
  const [deleting, setDeleting] = useState(null);
  const [busy, setBusy] = useState(false);
  const [deleteError, setDeleteError] = useState(null);
  const [deleteNotice, setDeleteNotice] = useState(null);
  const page = usePagedList('/api/habit-entries', DATE_RANGE);

  async function remove() {
    if (!deleting || busy) return;
    setBusy(true);
    setDeleteError(null);
    try {
      await apiFetch(`/api/habit-entries/${deleting.id}`, { method: 'DELETE' });
      setDeleteNotice(t('Habits_Deleted', weekdayShortDate(parseDate(deleting.date), language)));
      setDeleting(null);
      await page.reload();
    } catch (failure) {
      setDeleteError(errorMessages(failure)[0] ?? t('Entry_DeleteFailed'));
    } finally {
      setBusy(false);
    }
  }

  const title = <h1 className="ap-h1">{t('Habits_Title')}</h1>;
  if (page.error) return <div className="ap-main">{title}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main" aria-busy="true">{title}<p className="ap-muted" role="status">{t('App_Loading')}</p></div>;

  const entries = page.list.items;
  const filtered = hasFilters(page.values);
  const month = toIsoDate(new Date()).slice(0, 7);
  const thisMonth = filtered ? 0 : entries.filter((entry) => entry.date.startsWith(month)).length;
  const empty = page.list.totalCount === 0 && !filtered;
  const notice = deleteNotice ?? location.state?.notice;

  return (
    <div className="ap-main entry-list-page">
      <div className="ap-top">
        <div>
          {title}
          {thisMonth > 0 && <p className="ap-sub">{t('Habits_CountMonth', thisMonth, monthName(new Date(), language))}</p>}
        </div>
        {!empty && <AddButton to="/habitudes/nouvelle">{t('Habits_Add')}</AddButton>}
      </div>
      {notice && <StatusAlert kind="ok" style={{ marginBottom: 24 }}>{notice}</StatusAlert>}

      {!empty && (
        <ListFilters key={JSON.stringify(page.values)} filters={DATE_RANGE} values={page.values} onApply={page.setFilters} />
      )}

      {empty ? (
        <div className="ap-empty">
          <p>{t('Habits_Empty')}</p>
          <Link to="/habitudes/nouvelle" className="ap-btn ap-btn-main">{t('Habits_EmptyAction')}</Link>
        </div>
      ) : entries.length === 0 ? (
        <div className="ap-empty"><p>{t('Filters_NoResults')}</p></div>
      ) : (
        <>
          <div className="ap-tablebox">
            <table className="ap-table m-cards">
              <caption className="ap-sr">{t('Habits_Caption')}</caption>
              <thead>
                <tr>
                  <th scope="col">{t('Habits_Col_Day')}</th>
                  <th scope="col" className="ap-num">{t('Nights_Col_Score')}</th>
                  <th scope="col" className="ap-num">{t('Habit_Caffeine')}</th>
                  <th scope="col" className="ap-num">{t('Habit_Alcohol')}</th>
                  <th scope="col" className="ap-num">{t('Habit_Screen')}</th>
                  <th scope="col" className="ap-num">{t('Habit_Exercise')}</th>
                  <th scope="col" className="ap-num">{t('Habit_Stress')}</th>
                  <th scope="col" className="ap-num">{t('Habit_Nap')}</th>
                  <th scope="col"><span className="ap-sr">{t('Entry_Col_Actions')}</span></th>
                </tr>
              </thead>
              <tbody>
                {entries.map((entry) => {
                  const day = weekdayShortDate(parseDate(entry.date), language);
                  return (
                    <tr key={entry.id}>
                      <td><Link className="row-link" to={`/habitudes/${entry.id}`}>{day}</Link></td>
                      <td className="ap-num m-full" data-label={t('Nights_Col_Score')} style={{ fontWeight: 700 }}>{entry.habitScore}</td>
                      <td className="ap-num m-full" data-label={t('Habit_Caffeine')}>{t('Habit_CaffeineValue', entry.caffeineLastTime)}</td>
                      <td className="ap-num m-full" data-label={t('Habit_Alcohol')}>{t('Habit_AlcoholValue', entry.alcoholDrinks)}</td>
                      <td className="ap-num m-hide">{t('Format_Minutes', entry.screenMinutesBeforeBed)}</td>
                      <td className="ap-num m-hide">{t('Format_Minutes', entry.exerciseMinutes)}</td>
                      <td className="ap-num m-full" data-label={t('Habit_Stress')}>{entry.stressLevel} / 10</td>
                      <td className="ap-num m-hide">{t('Format_Minutes', entry.napMinutes)}</td>
                      <td className="m-r m-top">
                        <div className="table-actions entry-row-actions">
                          <Link to={`/habitudes/${entry.id}`} className="ap-link">
                            {t('Entry_Edit')}<span className="ap-sr"> {day}</span>
                          </Link>
                          <button type="button" className="ap-link ap-link-danger" disabled={busy}
                            onClick={() => { setDeleteError(null); setDeleting(entry); }}>
                            {t('Common_Delete')}<span className="ap-sr"> {day}</span>
                          </button>
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
          <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={page.list.totalCount} shown={entries.length} onChange={page.setPage} />
        </>
      )}
      <ConfirmDialog open={Boolean(deleting)} busy={busy}
        title={deleting ? t('HabitDelete_Title', weekdayShortDate(parseDate(deleting.date), language)) : ''}
        onCancel={() => setDeleting(null)} onConfirm={remove}>
        <p>{t('HabitDelete_Text')}</p>
        {deleteError && <p className="ap-err" role="alert">{deleteError}</p>}
      </ConfirmDialog>
    </div>
  );
}
