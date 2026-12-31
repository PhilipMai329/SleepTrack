// Page des crédits.
import { useEffect, useRef, useState } from 'react';
import { Link, useNavigate, useSearchParams } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import LoadError from '../../components/LoadError.jsx';
import Pagination from '../../components/Pagination.jsx';
import ListFilters from '../../components/ListFilters.jsx';
import { usePagedList } from '../../lib/usePagedList.js';
import { options } from '../../lib/listFilters.js';
import { hasFilters, PAGE_SIZE } from '../../lib/listQuery.js';
import { errorMessages } from '../../lib/apiErrors.js';
import { apiDate, decimal, mediumDate } from '../../format.js';
import { creditUnitKey } from './creditUnitKey.js';
import { useBalance } from '../../components/BalanceContext.jsx';

const POLL_DELAY_MS = 3000;
const POLL_ATTEMPTS = 10;

export const CREDIT_TYPES = ['FreeGrant', 'Purchase', 'Spend'];

export const CREDIT_FILTERS = [
  { name: 'type', api: 'type', type: 'select', label: 'Credits_Col_Type', options: options(CREDIT_TYPES, (type) => `Credits_Type_${type}`) }
];

const latestOrder = async (status) =>
  (await apiFetch(`/api/orders?pageSize=1${status ? `&status=${status}` : ''}`)).items[0];

export default function CreditsPage() {
  const { t, language: lang } = useTexts();
  const navigate = useNavigate();
  const headerBalance = useBalance();
  const [searchParams] = useSearchParams();
  const payment = useRef(searchParams.get('paiement'));
  const [notice, setNotice] = useState(null);
  const [buying, setBuying] = useState(false);
  const mounted = useRef(true);
  useEffect(() => {
    mounted.current = true;
    return () => { mounted.current = false; };
  }, []);
  const page = usePagedList('/api/credits', CREDIT_FILTERS, {
    load: async (url) => {
      const [credits, pack] = await Promise.all([apiFetch(url), apiFetch('/api/orders/credit-pack')]);
      return { ...credits, pack };
    },
    select: (data) => data.transactions
  });

  useEffect(() => {
    const result = payment.current;
    payment.current = null;
    if (!result) return;
    navigate('/credits', { replace: true });

    async function afterPayment() {
      if (result === 'annule') {
        const pending = await latestOrder('Pending');
        if (pending) await apiFetch(`/api/orders/${pending.id}/cancel`, { method: 'POST' });
        if (mounted.current) setNotice({ kind: 'info', key: 'Credits_Buy_Cancelled' });
        return;
      }

      for (let attempt = 0; attempt < POLL_ATTEMPTS && mounted.current; attempt += 1) {
        const order = await latestOrder();
        if (order?.status === 'Paid') {
          setNotice({ kind: 'ok', key: 'Credits_Buy_Success', args: [order.creditsGranted] });
          page.reload();
          headerBalance.refresh();
          return;
        }
        setNotice({ kind: 'info', key: 'Credits_Buy_Pending' });
        await new Promise((resolve) => setTimeout(resolve, POLL_DELAY_MS));
      }
    }

    afterPayment().catch(() => mounted.current && setNotice({ kind: 'err', key: 'Common_LoadError' }));
  }, []);

  async function buy() {
    setBuying(true);
    setNotice(null);
    try {
      const checkout = await apiFetch('/api/orders/checkout', { method: 'POST' });
      window.location.assign(checkout.checkoutUrl);
    } catch (error) {
      setNotice({ kind: 'err', text: errorMessages(error)[0] ?? t('Credits_Buy_Error') });
      setBuying(false);
    }
  }

  if (page.error) return <div className="ap-main"><h1 className="ap-h1">{t('Credits_Title')}</h1><LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main" aria-busy="true"><h1 className="ap-h1">{t('Credits_Title')}</h1></div>;

  const { balance, pack } = page.data;
  const transactions = page.list.items;
  const filtered = hasFilters(page.values);
  const price = decimal(pack.priceUsd, lang, 2);

  return (
    <div className="ap-main">
      <h1 className="ap-h1">{t('Credits_Title')}</h1>

      {notice && <StatusAlert kind={notice.kind} style={{ marginTop: 24 }}>{notice.key ? t(notice.key, ...(notice.args ?? [])) : notice.text}</StatusAlert>}

      <div className="ap-grid2" style={{ marginTop: 24 }}>
        <section className="ap-card" aria-labelledby="credits-balance-title">
          <h2 id="credits-balance-title" className="ap-h3">{t('Credits_Balance')}</h2>
          <p className="db-big" style={{ marginTop: 16 }}>{balance}<span> {t(creditUnitKey(balance))}</span></p>
          <p className="ap-muted" style={{ margin: '12px 0 0' }}>{t('Credits_PerReport')}</p>
          <Link className="ap-link" to="/rapports">{t('Credits_GoToReports')}</Link>
        </section>
        <section className="ap-card" aria-labelledby="credits-buy-title" style={{ background: 'var(--soft)', borderColor: 'var(--line-mid)' }}>
          <h2 id="credits-buy-title" className="ap-h3">{t('Credits_Buy_Title')}</h2>
          <p style={{ margin: '16px 0 0', font: '700 30px/1.2 var(--font)' }}>{t('Credits_Buy_Offer', pack.credits, price)}</p>
          <p className="ap-muted" style={{ margin: '8px 0 0' }}>{t('Credits_Buy_OneTime')}</p>
          <button type="button" className="ap-btn ap-btn-main" style={{ marginTop: 20 }} onClick={buy} disabled={buying}>
            {t('Credits_Buy_Button', pack.credits, price)}
            <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
              <path d="M14 4h6v6M20 4l-9 9M18 14v5a1 1 0 0 1-1 1H5a1 1 0 0 1-1-1V7a1 1 0 0 1 1-1h5" />
            </svg>
          </button>
          <p className="ap-help" style={{ marginTop: 12 }}>{t('Credits_Buy_Redirect')}</p>
          <p className="ap-help" style={{ marginTop: 4 }}>{t('Credits_Buy_TestNote')}</p>
        </section>
      </div>

      <section aria-labelledby="credits-history-title" style={{ marginTop: 48 }}>
        <h2 id="credits-history-title" className="ap-h2" style={{ marginBottom: 16 }}>{t('Credits_History')}</h2>
        {(filtered || page.list.totalCount > 0) && (
          <ListFilters key={JSON.stringify(page.values)} filters={CREDIT_FILTERS} values={page.values} onApply={page.setFilters}
            label={t('Credits_Filters')} />
        )}
        {transactions.length === 0 ? (
          <div className="ap-empty"><p>{t(filtered ? 'Filters_NoResults' : 'Credits_Empty')}</p></div>
        ) : (
          <div className="ap-tablebox">
            <table className="ap-table">
              <caption className="visually-hidden">{t('Credits_Caption')}</caption>
              <thead>
                <tr>
                  <th scope="col">{t('Credits_Col_Date')}</th>
                  <th scope="col">{t('Credits_Col_Type')}</th>
                  <th scope="col" className="ap-num">{t('Credits_Col_Amount')}</th>
                  <th scope="col" className="ap-num">{t('Credits_Col_BalanceAfter')}</th>
                </tr>
              </thead>
              <tbody>
                {transactions.map((item) => (
                  <tr key={item.id}>
                    <td>{mediumDate(apiDate(item.createdAt), lang)}</td>
                    <td>{item.typeLabel}</td>
                    <td className="ap-num" style={{ fontWeight: 600, color: item.amount > 0 ? 'var(--ok)' : 'var(--ink)' }}>
                      {item.amount > 0 ? `+${item.amount}` : String(item.amount).replace('-', '−')}
                    </td>
                    <td className="ap-num">{item.balance}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        )}
        <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={page.list.totalCount} shown={transactions.length} onChange={page.setPage} />
      </section>
    </div>
  );
}
