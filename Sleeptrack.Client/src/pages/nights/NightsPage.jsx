// Liste des nuits.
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
import { duration, monthName, nightRange, toIsoDate } from '../../format.js';
import { minutesInBed, timeOf } from '../entries/entries.js';
import { AddButton } from '../entries/EntryFields.jsx';

export const clockText = (hhmm, t) => t('Format_Clock', Number(hhmm.slice(0, 2)), hhmm.slice(3));

export async function loadNightsPage(url) {
  const entries = await apiFetch(url);
  const dates = entries.items.map((entry) => entry.date).sort();
  const scores = dates.length === 0 ? [] : await apiFetch(`/api/scores?from=${dates[0]}&to=${dates[dates.length - 1]}`);
  return { entries, scores: Object.fromEntries(scores.map((score) => [score.date, score.totalScore])) };
}

export default function NightsPage() {
  const { t, language } = useTexts();
  const location = useLocation();
  const [deleting, setDeleting] = useState(null);
  const [busy, setBusy] = useState(false);
  const [deleteError, setDeleteError] = useState(null);
  const [deleteNotice, setDeleteNotice] = useState(null);
  const page = usePagedList('/api/sleep-entries', DATE_RANGE, { load: loadNightsPage, select: (data) => data.entries });

  async function remove() {
    if (!deleting || busy) return;
    setBusy(true);
    setDeleteError(null);
    try {
      await apiFetch(`/api/sleep-entries/${deleting.id}`, { method: 'DELETE' });
      setDeleteNotice(t('Nights_Deleted', nightRange(deleting.date, language, t)));
      setDeleting(null);
      await page.reload();
    } catch (failure) {
      setDeleteError(errorMessages(failure)[0] ?? t('Entry_DeleteFailed'));
    } finally {
      setBusy(false);
    }
  }

  const title = <h1 className="ap-h1">{t('Nights_Title')}</h1>;
  if (page.error) return <div className="ap-main">{title}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main" aria-busy="true">{title}<p className="ap-muted" role="status">{t('App_Loading')}</p></div>;

  const { scores } = page.data;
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
          {thisMonth > 0 && <p className="ap-sub">{t('Nights_CountMonth', thisMonth, monthName(new Date(), language))}</p>}
        </div>
        {!empty && <AddButton to="/nuits/nouvelle">{t('Nights_Add')}</AddButton>}
      </div>
      {notice && <StatusAlert kind="ok" style={{ marginBottom: 24 }}>{notice}</StatusAlert>}

      {!empty && (
        <ListFilters key={JSON.stringify(page.values)} filters={DATE_RANGE} values={page.values} onApply={page.setFilters} />
      )}

      {empty ? (
        <div className="ap-empty">
          <p>{t('Nights_Empty')}</p>
          <Link to="/nuits/nouvelle" className="ap-btn ap-btn-main">{t('Nights_EmptyAction')}</Link>
        </div>
      ) : entries.length === 0 ? (
        <div className="ap-empty"><p>{t('Filters_NoResults')}</p></div>
      ) : (
        <>
          <div className="ap-tablebox">
            <table className="ap-table m-cards">
              <caption className="ap-sr">{t('Nights_Caption')}</caption>
              <thead>
                <tr>
                  <th scope="col">{t('Dashboard_Col_Night')}</th>
                  <th scope="col" className="ap-num">{t('Nights_Col_Score')}</th>
                  <th scope="col">{t('Dashboard_Col_Bed')}</th>
                  <th scope="col">{t('Dashboard_Col_Wake')}</th>
                  <th scope="col" className="ap-num">{t('Dashboard_Col_Duration')}</th>
                  <th scope="col" className="ap-num">{t('Nights_Col_Onset')}</th>
                  <th scope="col" className="ap-num">{t('Nights_Col_Awakenings')}</th>
                  <th scope="col" className="ap-num">{t('Nights_Col_Quality')}</th>
                  <th scope="col" className="ap-num">{t('Nights_Col_Refreshment')}</th>
                  <th scope="col"><span className="ap-sr">{t('Entry_Col_Actions')}</span></th>
                </tr>
              </thead>
              <tbody>
                {entries.map((entry) => {
                  const night = nightRange(entry.date, language, t);
                  const slept = minutesInBed(entry) - entry.sleepOnsetMinutes;
                  const score = scores[entry.date];
                  return (
                    <tr key={entry.id}>
                      <td><Link className="row-link" to={`/nuits/${entry.id}`}>{night}</Link></td>
                      <td className="ap-num m-r" data-label={t('Nights_Col_Score')} style={{ fontWeight: 700 }}>{score ?? '—'}</td>
                      <td className="m-hide">{clockText(timeOf(entry.bedTime), t)}</td>
                      <td className="m-hide">{clockText(timeOf(entry.wakeTime), t)}</td>
                      <td className="ap-num" data-label={t('Dashboard_Col_Duration')}>{duration(Math.max(slept, 0) / 60, t)}</td>
                      <td className="ap-num m-hide">{t('Format_Minutes', entry.sleepOnsetMinutes)}</td>
                      <td className="ap-num m-hide">{entry.awakenings}</td>
                      <td className="ap-num m-hide">{entry.qualityRating} / 10</td>
                      <td className="ap-num m-hide">{entry.refreshmentRating} / 10</td>
                      <td className="m-r">
                        <div className="table-actions entry-row-actions">
                          <Link to={`/nuits/${entry.id}`} className="ap-link">
                            {t('Entry_Edit')}<span className="ap-sr"> {night}</span>
                          </Link>
                          <button type="button" className="ap-link ap-link-danger" disabled={busy}
                            onClick={() => { setDeleteError(null); setDeleting(entry); }}>
                            {t('Common_Delete')}<span className="ap-sr"> {night}</span>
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
        title={deleting ? nightRange(deleting.date, language, t, 'NightDelete_Title') : ''}
        onCancel={() => setDeleting(null)} onConfirm={remove}>
        <p>{t('NightDelete_Text')}</p>
        {deleteError && <p className="ap-err" role="alert">{deleteError}</p>}
      </ConfirmDialog>
    </div>
  );
}
