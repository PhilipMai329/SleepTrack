// Transactions et rapports dans l'administration.
import { Link, useSearchParams } from 'react-router';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { usePagedList } from '../../lib/usePagedList.js';
import { DATE_RANGE, options } from '../../lib/listFilters.js';
import { hasFilters, PAGE_SIZE } from '../../lib/listQuery.js';
import { apiDate, mediumDate } from '../../format.js';
import PageHeading from '../../components/PageHeading.jsx';
import LoadError from '../../components/LoadError.jsx';
import Pagination from '../../components/Pagination.jsx';
import ListFilters from '../../components/ListFilters.jsx';

const ID = /^[0-9a-f]{24}$/i;

export const TRANSACTION_FILTERS = [
  { name: 'type', api: 'type', type: 'select', label: 'Credits_Col_Type',
    options: options(['FreeGrant', 'Purchase', 'Spend'], (type) => `Credits_Type_${type}`) },
  ...DATE_RANGE
];
export const REPORT_FILTERS = DATE_RANGE;

export default function AdminActivityPage({ reports = false }) {
  const { t, language } = useTexts();
  const [searchParams] = useSearchParams();
  const userId = ID.test(searchParams.get('utilisateur') ?? '') ? searchParams.get('utilisateur') : '';
  const filters = reports ? REPORT_FILTERS : TRANSACTION_FILTERS;
  const page = usePagedList(reports ? '/api/admin/reports' : '/api/admin/transactions', filters,
    { extra: { userId }, keep: { utilisateur: userId } });
  const title = t(reports ? 'AdminUsers_Reports_Title' : 'AdminUsers_Transactions_Title');
  const items = page.list?.items ?? [];
  const filtered = hasFilters(page.values) || Boolean(userId);
  const account = items[0]?.userEmail || userId;

  return (
    <div className="ap-main admin-page">
      <PageHeading eyebrow={t('Common_Administration')} title={title} />
      {userId && (
        <p className="ap-muted" role="status">
          {t('Filters_Account', account)} · <Link className="ap-link" to={reports ? '/admin/rapports' : '/admin/transactions'}>{t('Filters_AllAccounts')}</Link>
        </p>
      )}
      <ListFilters key={JSON.stringify(page.values)} filters={filters} values={page.values} onApply={page.setFilters} />
      {page.error ? <LoadError onRetry={page.reload} /> : !page.list ? <p role="status">{t('App_Loading')}</p> : items.length === 0 ? (
        <p className="ap-empty">{t(filtered ? 'Filters_NoResults' : reports ? 'AdminUsers_Reports_Empty' : 'AdminUsers_Transactions_Empty')}</p>
      ) : (
        <div className="ap-tablebox">
          <table className="ap-table admin-table">
            <caption className="ap-sr">{title}</caption>
            <thead><tr>
              <th scope="col">{t('AdminUsers_Col_User')}</th><th scope="col">{t('Common_Date')}</th>
              {reports ? <><th scope="col">{t('AdminUsers_Col_Period')}</th><th scope="col">{t('AdminUsers_Col_Pdf')}</th></> : <><th scope="col">{t('Credits_Col_Type')}</th><th scope="col">{t('Credits_Col_Amount')}</th><th scope="col">{t('Credits_Col_BalanceAfter')}</th></>}
            </tr></thead>
            <tbody>{items.map(item => <tr key={item.id}>
              <th scope="row">{item.userEmail || '—'}</th>
              <td data-label={t('Common_Date')}>{mediumDate(apiDate(item.createdAt), language)}</td>
              {reports ? <>
                <td data-label={t('AdminUsers_Col_Period')}>{mediumDate(apiDate(item.dateRangeStart), language)} — {mediumDate(apiDate(item.dateRangeEnd), language)}</td>
                <td data-label={t('AdminUsers_Col_Pdf')}>{t(item.hasPdf ? 'AdminUsers_Pdf_Yes' : 'AdminUsers_Pdf_No')}</td>
              </> : <>
                <td data-label={t('Credits_Col_Type')}>{item.typeLabel}</td>
                <td data-label={t('Credits_Col_Amount')}>{item.amount > 0 ? '+' : ''}{item.amount}</td>
                <td data-label={t('Credits_Col_BalanceAfter')}>{item.balance}</td>
              </>}
            </tr>)}</tbody>
          </table>
        </div>
      )}
      {page.list && <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={page.list.totalCount} shown={items.length} onChange={page.setPage} />}
    </div>
  );
}
