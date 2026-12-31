// Détail d'un rapport.
import { useEffect, useState } from 'react';
import { Link, useLocation, useParams } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import LoadError from '../../components/LoadError.jsx';
import { usePageData } from '../../lib/usePageData.js';
import { apiDate, decimal, fullDate, parseDate, shortDate, periodParts } from '../../format.js';
import ReportActions from './ReportActions.jsx';

const dayMonth = (value, lang) => (/^\d{4}-\d{2}-\d{2}$/.test(value ?? '') ? shortDate(parseDate(value), lang) : value ?? '');

const TREND_KEYS = { Up: 'Reports_Trend_Up', Down: 'Reports_Trend_Down', Stable: 'Reports_Trend_Stable', None: 'Reports_Trend_None' };

export default function ReportDetailPage() {
  const { id } = useParams();
  const location = useLocation();
  const { t, language: lang } = useTexts();
  const [notice, setNotice] = useState(location.state?.notice ? { kind: 'ok', text: location.state.notice } : null);
  useEffect(() => { if (location.state?.notice) window.history.replaceState({}, ''); }, [location.state]);
  const page = usePageData(async () => {
    const [report, me] = await Promise.all([apiFetch(`/api/reports/${id}`), apiFetch('/api/users/me')]);
    return { report, email: me?.email };
  });

  const back = (
    <Link className="ap-back" to="/rapports">
      <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M15 18l-6-6 6-6" /></svg>
      {t('Reports_BackToList')}
    </Link>
  );

  if (page.error?.status === 404) {
    return <div className="ap-main">{back}<div className="ap-empty" style={{ marginTop: 24 }}><p>{t('Reports_Unavailable')}</p></div></div>;
  }
  if (page.error) return <div className="ap-main">{back}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main" aria-busy="true">{back}</div>;

  const { report, email } = page.data;
  const scores = report.scores;
  const n = (value) => (value == null ? '—' : decimal(value, lang));
  const pct = (value, max) => (value == null ? 0 : Math.round((100 * value) / max));

  return (
    <div className="ap-main">
      {back}
      <div className="ap-top" style={{ marginTop: 8 }}>
        <div>
          <h1 className="ap-h1">{t('Reports_Period', ...periodParts(apiDate(report.dateRangeStart), apiDate(report.dateRangeEnd), lang))}</h1>
          <p className="ap-sub">{t('Reports_Col_Created')} {fullDate(apiDate(report.createdAt), lang)}</p>
        </div>
        <ReportActions report={report} onResult={setNotice} />
      </div>
      {email && <p className="ap-help" style={{ margin: '-16px 0 24px' }}>{t('Reports_Email_Hint', email)}</p>}
      {notice && <StatusAlert kind={notice.kind} style={{ marginBottom: 24 }}>{notice.text}</StatusAlert>}

      {!scores ? (
        <div className="ap-empty"><p>{t('Reports_Unavailable')}</p></div>
      ) : (
        <section className="ap-card" aria-labelledby="report-scores-title">
          <h2 id="report-scores-title" className="ap-h2">{t('Reports_Scores_Title')}</h2>
          <div className="ap-grid2" style={{ marginTop: 24, alignItems: 'start' }}>
            <div>
              <p className="ap-muted" style={{ margin: 0, fontSize: 14, fontWeight: 500 }}>{t('Score_Sleep')}</p>
              <p className="db-big">{n(scores.averageTotal)}<span> / 100</span></p>
              <dl className="db-bars">
                <Bar label={t('Score_Duration')} value={scores.averageDuration} max={40} n={n} pct={pct} />
                <Bar label={t('Score_Quality')} value={scores.averageQuality} max={30} n={n} pct={pct} />
                <Bar label={t('Score_Routine')} value={scores.averageRoutine} max={30} n={n} pct={pct} />
              </dl>
              <p className="ap-muted" style={{ margin: '16px 0 0' }}>
                {t('Score_Habit')} : <strong style={{ color: 'var(--ink)' }}>{n(scores.averageHabit)} / 100</strong>
              </p>
              <p className="ap-help" style={{ marginTop: 8 }}>{t('Reports_Scores_Caption', scores.nights, scores.habitDays)}</p>
            </div>
            <div>
              <dl className="ap-dl" style={{ gridTemplateColumns: 'minmax(0, 1fr) auto' }}>
                <dt>{t('Reports_BestNight')}</dt>
                <dd>{scores.bestNightDate ? `${dayMonth(scores.bestNightDate, lang)} · ` : ''}{scores.bestNight} / 100</dd>
                <dt>{t('Reports_WorstNight')}</dt>
                <dd>{scores.worstNightDate ? `${dayMonth(scores.worstNightDate, lang)} · ` : ''}{scores.worstNight} / 100</dd>
              </dl>
              <div className="ap-alert ap-alert-info" style={{ marginTop: 20 }}>
                <p>{t(TREND_KEYS[scores.trend] ?? TREND_KEYS.None, n(scores.firstHalfAverage), n(scores.secondHalfAverage))}</p>
              </div>
            </div>
          </div>
        </section>
      )}

      {report.recommendations.length > 0 && (
        <section className="ap-card" aria-labelledby="report-recommendations-title" style={{ marginTop: 24 }}>
          <h2 id="report-recommendations-title" className="ap-h2">{t('Reports_Recommendations_Title')}</h2>
          <ol style={{ margin: '16px 0 0', paddingLeft: 24, display: 'flex', flexDirection: 'column', gap: 12, maxWidth: '70ch' }}>
            {report.recommendations.map((item) => <li key={item.code}>{item.text || item.code}</li>)}
          </ol>
        </section>
      )}

      {report.aiSummaryText && (
        <section className="ap-card" aria-labelledby="report-summary-title" style={{ marginTop: 24 }}>
          <h2 id="report-summary-title" className="ap-h2">{t('Reports_Summary_Title')}</h2>
          <p style={{ margin: '16px 0 0', maxWidth: '70ch' }}>{report.aiSummaryText}</p>
        </section>
      )}

      {scores?.daily.length > 0 && (
        <section aria-labelledby="report-nights-title" style={{ marginTop: 40 }}>
          <h2 id="report-nights-title" className="ap-h2" style={{ marginBottom: 16 }}>{t('Reports_Nights_Caption')}</h2>
          <div className="ap-tablebox">
            <table className="ap-table">
              <thead>
                <tr>
                  <th scope="col">{t('Credits_Col_Date')}</th>
                  <th scope="col" className="ap-num">{t('Reports_Col_Total')}</th>
                  <th scope="col" className="ap-num">{t('Score_Duration')}</th>
                  <th scope="col" className="ap-num">{t('Score_Quality')}</th>
                  <th scope="col" className="ap-num">{t('Score_Routine')}</th>
                </tr>
              </thead>
              <tbody>
                {scores.daily.map((night) => (
                  <tr key={night.date}>
                    <td>{dayMonth(night.date, lang)}</td>
                    <td className="ap-num" style={{ fontWeight: 700 }}>{night.total}</td>
                    <td className="ap-num">{night.duration} / 40</td>
                    <td className="ap-num">{night.quality} / 30</td>
                    <td className="ap-num">{night.routine} / 30</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </section>
      )}
    </div>
  );
}

function Bar({ label, value, max, n, pct }) {
  return (
    <div className="db-bar">
      <dt>{label}</dt>
      <dd className="db-track" aria-hidden="true"><div className="db-fill" style={{ width: `${pct(value, max)}%` }} /></dd>
      <dd className="ap-num" style={{ fontWeight: 600 }}>{n(value)} / {max}</dd>
    </div>
  );
}
