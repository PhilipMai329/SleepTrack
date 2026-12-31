// Page des commandes.
import { useState } from 'react';
import { Link, useParams } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { usePageData } from '../../lib/usePageData.js';
import { usePagedList } from '../../lib/usePagedList.js';
import { options } from '../../lib/listFilters.js';
import { hasFilters, PAGE_SIZE } from '../../lib/listQuery.js';
import { errorMessages } from '../../lib/apiErrors.js';
import { apiDate, mediumDate } from '../../format.js';
import PageHeading from '../../components/PageHeading.jsx';
import ConfirmDialog from '../../components/ConfirmDialog.jsx';
import LoadError from '../../components/LoadError.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import Pagination from '../../components/Pagination.jsx';
import ListFilters from '../../components/ListFilters.jsx';
import { NotFoundPage } from '../public/InfoPages.jsx';

export const ORDER_STATUSES = ['Pending', 'Paid', 'Failed'];

export const ORDER_FILTERS = [
  { name: 'statut', api: 'status', type: 'select', label: 'Web_Status', options: options(ORDER_STATUSES, (status) => `Web_OrderStatus_${status}`) }
];

export default function OrdersPage() {
  const { id } = useParams();
  return id ? <OrderDetail id={id} /> : <OrderList />;
}

function OrderList() {
  const { t } = useTexts();
  const page = usePagedList('/api/orders', ORDER_FILTERS);
  const filtered = hasFilters(page.values);
  const orders = page.list?.items ?? [];
  return (
    <OrdersLayout page={page}>
      {page.list && (filtered || page.list.totalCount > 0) && (
        <ListFilters key={JSON.stringify(page.values)} filters={ORDER_FILTERS} values={page.values} onApply={page.setFilters} />
      )}
      {page.list && (orders.length === 0
        ? <p className="ap-empty">{t(filtered ? 'Filters_NoResults' : 'Web_NoOrders')}</p>
        : <OrderTable orders={orders} onCancelled={page.reload} />)}
      {page.list && <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={page.list.totalCount} shown={orders.length} onChange={page.setPage} />}
    </OrdersLayout>
  );
}

function OrderDetail({ id }) {
  const { t } = useTexts();
  const page = usePageData(() => apiFetch(`/api/orders/${encodeURIComponent(id)}`), [id]);
  if (page.error?.status === 404) return <NotFoundPage />;
  return (
    <OrdersLayout page={page}>
      <Link className="editorial-link" to="/commandes">← {t('Common_BackToList')}</Link>
      {page.data && <OrderTable orders={[page.data]} onCancelled={page.reload} />}
    </OrdersLayout>
  );
}

function OrdersLayout({ page, children }) {
  const { t } = useTexts();
  return (
    <div className="ap-main">
      <PageHeading title={t('Web_Orders')} intro={t('Web_OrdersIntro')}><Link className="ap-btn ap-btn-line" to="/credits">{t('Nav_Credits')} ↗</Link></PageHeading>
      {page.error ? <LoadError onRetry={page.reload} /> : !page.data ? <p role="status">{t('App_Loading')}</p> : children}
    </div>
  );
}

function OrderTable({ orders, onCancelled }) {
  const { t, language } = useTexts();
  const [cancel, setCancel] = useState(null);
  const [busy, setBusy] = useState(false);
  const [error, setError] = useState(null);

  async function cancelOrder() {
    setBusy(true); setError(null);
    try { await apiFetch(`/api/orders/${cancel.id}/cancel`, { method: 'POST' }); setCancel(null); await onCancelled(); }
    catch (failure) { setError(failure); }
    setBusy(false);
  }

  return (
    <>
      {error && <StatusAlert kind="err">{errorMessages(error)[0] || t('Common_LoadError')}</StatusAlert>}
      <div className="ap-tablebox"><table className="ap-table"><thead><tr><th>{t('Web_Order')}</th><th>{t('Common_Date')}</th><th>{t('Web_Amount')}</th><th>{t('Web_Status')}</th><th>{t('Common_Actions')}</th></tr></thead><tbody>{orders.map(order => <tr key={order.id}><th scope="row"><Link to={`/commandes/${order.id}`}>{order.id.slice(-8)}</Link></th><td>{mediumDate(apiDate(order.createdAt), language)}</td><td>{new Intl.NumberFormat(language, { style: 'currency', currency: 'USD' }).format(order.amountUsd)}</td><td><span className="status-tag">{t(`Web_OrderStatus_${order.status}`)}</span>{order.status === 'Paid' && <small>{t('Web_CreditCount', order.creditsGranted)}</small>}</td><td>{order.status === 'Pending' && <button className="ap-link" type="button" onClick={() => setCancel(order)}>{t('Common_Cancel')}</button>}</td></tr>)}</tbody></table></div>
      <ConfirmDialog open={Boolean(cancel)} busy={busy} title={t('Web_CancelOrder')} onCancel={() => setCancel(null)} onConfirm={cancelOrder}><p>{t('Web_CancelOrderIntro')}</p></ConfirmDialog>
    </>
  );
}
