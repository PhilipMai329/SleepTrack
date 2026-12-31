// Page des rapports.
import { useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import LoadError from '../../components/LoadError.jsx';
import Pagination from '../../components/Pagination.jsx';
import ListFilters from '../../components/ListFilters.jsx';
import { usePagedList } from '../../lib/usePagedList.js';
import { DATE_RANGE } from '../../lib/listFilters.js';
import { hasFilters, PAGE_SIZE } from '../../lib/listQuery.js';
import { errorMessages, fieldErrors } from '../../lib/apiErrors.js';
import { addDays, apiDate, mediumDate, periodParts, toIsoDate } from '../../format.js';
import { creditUnitKey } from '../credits/creditUnitKey.js';
import ReportActions from './ReportActions.jsx';
import { useBalance } from '../../components/BalanceContext.jsx';

const REPORT_COST = 1;

export default function ReportsPage() {
  const { t, language: lang } = useTexts();
  const navigate = useNavigate();
  const headerBalance = useBalance();
  const page = usePagedList('/api/reports', DATE_RANGE, {
    load: async (url) => {
      const [credits, reports] = await Promise.all([apiFetch('/api/credits?pageSize=1'), apiFetch(url)]);
      return { balance: credits.balance, reports };
    },
    select: (data) => data.reports
  });

  const [form, setForm] = useState({ startDate: toIsoDate(addDays(new Date(), -29)), endDate: toIsoDate(addDays(new Date(), -0)) });
  const [submitting, setSubmitting] = useState(false);
  const [error, setError] = useState(null);
  const [notice, setNotice] = useState(null);

  if (page.error) return <div className="ap-main"><h1 className="ap-h1">{t('Reports_Title')}</h1><LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main" aria-busy="true"><h1 className="ap-h1">{t('Reports_Title')}</h1></div>;

  const { balance } = page.data;
  const reports = page.list.items;
  const filtered = hasFilters(page.values);
  const canGenerate = balance >= REPORT_COST;
  const fields = fieldErrors(error);

  async function generate(event) {
    event.preventDefault();
    setSubmitting(true);
    setError(null);
    try {
      const report = await apiFetch('/api/reports', { method: 'POST', body: form });
      headerBalance.refresh();
      navigate(`/rapports/${report.id}`, { state: { notice: t('Reports_Created') } });
    } catch (failure) {
      setError(failure);
      if (failure.status === 402) page.reload();
      setSubmitting(false);
    }
  }

  return (
    <div className="ap-main">
      <div className="ap-top"><h1 className="ap-h1">{t('Reports_Title')}</h1></div>

      {notice && <StatusAlert kind={notice.kind} style={{ marginBottom: 24 }}>{notice.text}</StatusAlert>}

      <section className="ap-card" aria-labelledby="reports-new-title">
        <div className="ap-row" style={{ justifyContent: 'space-between' }}>
          <h2 id="reports-new-title" className="ap-h2">{t('Reports_New_Title')}</h2>
          <p className="ap-muted" style={{ margin: 0 }}>
            {t('Reports_BalanceLabel')} <strong style={{ color: 'var(--ink)' }}>{balance} {t(creditUnitKey(balance))}</strong>
          </p>
        </div>

        {!canGenerate && (
          <StatusAlert kind="err" style={{ marginTop: 20 }}>
            <p style={{ fontWeight: 600 }}>{t('Reports_NoCredits_Balance', balance)}</p>
            <Link className="ap-btn ap-btn-main ap-btn-sm" style={{ marginTop: 12 }} to="/credits">{t('Reports_BuyCredits')}</Link>
          </StatusAlert>
        )}

        <form onSubmit={generate} style={{ marginTop: 20 }} noValidate>
          {error && !fields.startDate && !fields.endDate && errorMessages(error).length > 0 && (
            <StatusAlert kind="err" style={{ marginBottom: 20 }}>{errorMessages(error)[0]}</StatusAlert>
          )}
          <div className="ap-row" style={{ alignItems: 'flex-start', gap: 16, opacity: canGenerate ? undefined : 0.55 }}>
            <DateField id="report-start" label={t('Reports_StartDate')} value={form.startDate} error={fields.startDate}
              disabled={!canGenerate} onChange={(startDate) => setForm({ ...form, startDate })} />
            <DateField id="report-end" label={t('Reports_EndDate')} value={form.endDate} error={fields.endDate}
              disabled={!canGenerate} onChange={(endDate) => setForm({ ...form, endDate })} />
            <div className="ap-field">
              <span className="ap-legend" aria-hidden="true">&nbsp;</span>
              <button type="submit" className="ap-btn ap-btn-main" disabled={!canGenerate || submitting}>{t('Reports_Generate')}</button>
            </div>
          </div>
        </form>
        <p className="ap-help" style={{ marginTop: 12 }}>{t('Reports_Help')}</p>
      </section>

      <section aria-labelledby="reports-list-title" style={{ marginTop: 48 }}>
        <h2 id="reports-list-title" className="ap-h2" style={{ marginBottom: 16 }}>{t('Reports_List_Title')}</h2>
        {(filtered || page.list.totalCount > 0) && (
          <ListFilters key={JSON.stringify(page.values)} filters={DATE_RANGE} values={page.values} onApply={page.setFilters}
            label={t('Reports_Filters')} />
        )}
        {reports.length === 0 ? (
          <div className="ap-empty"><p>{t(filtered ? 'Filters_NoResults' : 'Reports_Empty')}</p></div>
        ) : (
          <div className="ap-tablebox">
            <table className="ap-table m-cards">
              <thead>
                <tr>
                  <th scope="col">{t('Reports_Col_Period')}</th>
                  <th scope="col">{t('Reports_Col_Created')}</th>
                  <th scope="col"><span className="visually-hidden">{t('Reports_SendEmail')}</span></th>
                </tr>
              </thead>
              <tbody>
                {reports.map((report) => (
                  <tr key={report.id}>
                    <td className="m-full">
                      <Link className="row-link" to={`/rapports/${report.id}`}>
                        {t('Reports_Period', ...periodParts(apiDate(report.dateRangeStart), apiDate(report.dateRangeEnd), lang))}
                      </Link>
                    </td>
                    <td className="m-full ap-muted">{mediumDate(apiDate(report.createdAt), lang)}</td>
                    <td className="m-full">
                      <ReportActions report={report} compact onResult={setNotice} />
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={page.list.totalCount} shown={reports.length} onChange={page.setPage} />
      </section>
    </div>
  );
}

function DateField({ id, label, value, error, disabled, onChange }) {
  return (
    <div className="ap-field">
      <label htmlFor={id}>{label}</label>
      <input id={id} type="date" className="ap-input" value={value} required disabled={disabled}
        aria-invalid={error ? 'true' : undefined} aria-describedby={error ? `${id}-error` : undefined}
        onChange={(event) => onChange(event.target.value)} />
      {error && <span id={`${id}-error`} className="ap-err">{error}</span>}
    </div>
  );
}
