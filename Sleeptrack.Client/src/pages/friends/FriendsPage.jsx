// Page Amis.
import { useEffect, useState } from 'react';
import { Link } from 'react-router';
import Pagination from '../../components/Pagination.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import LoadError from '../../components/LoadError.jsx';
import ConfirmDialog from '../../components/ConfirmDialog.jsx';
import { useFriendRequests } from '../../components/FriendRequestsContext.jsx';
import { usePagedList } from '../../lib/usePagedList.js';
import { usePageData } from '../../lib/usePageData.js';
import { lastPage, PAGE_SIZE } from '../../lib/listQuery.js';
import { errorMessages, fieldErrors } from '../../lib/apiErrors.js';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { apiDate, mediumDate } from '../../format.js';
import { described, Field } from '../entries/EntryFields.jsx';

export const REQUESTS_PAGE_SIZE = 5;

function useRequests(direction) {
  const [page, setPage] = useState(1);
  const data = usePageData(
    () => apiFetch(`/api/friends/requests?direction=${direction}&page=${page}&pageSize=${REQUESTS_PAGE_SIZE}`),
    [page]
  );
  const total = data.data?.totalCount;
  const items = data.data?.items?.length;
  useEffect(() => {
    if (total != null && items === 0 && page > 1) setPage(lastPage(total, REQUESTS_PAGE_SIZE));
  }, [total, items, page]);
  return { ...data, page, setPage };
}

export default function FriendsPage() {
  const { t, language } = useTexts();
  const badge = useFriendRequests();
  const friends = usePagedList('/api/friends', []);
  const received = useRequests('Received');
  const sent = useRequests('Sent');

  const [email, setEmail] = useState('');
  const [emailError, setEmailError] = useState(null);
  const [sending, setSending] = useState(false);
  const [busyId, setBusyId] = useState(null);
  const [notice, setNotice] = useState(null);
  const [actionError, setActionError] = useState(null);
  const [removing, setRemoving] = useState(null);
  const [removeError, setRemoveError] = useState(null);

  const date = (value) => mediumDate(apiDate(value), language);

  async function sendRequest(event) {
    event.preventDefault();
    if (sending) return;
    setNotice(null);
    setActionError(null);
    if (!email.trim()) {
      setEmailError(t('Friends_Email_Required'));
      return;
    }
    setSending(true);
    setEmailError(null);
    try {
      const result = await apiFetch('/api/friends/requests', { method: 'POST', body: { email: email.trim() } });
      setNotice(result?.message ?? t('Friends_RequestSent'));
      setEmail('');
      sent.reload();
      friends.reload();
      received.reload();
      badge.refresh();
    } catch (failure) {
      setEmailError(fieldErrors(failure).email ?? errorMessages(failure)[0] ?? t('Friends_ActionFailed'));
    } finally {
      setSending(false);
    }
  }

  async function run(id, call, message, lists) {
    if (busyId) return;
    setBusyId(id);
    setNotice(null);
    setActionError(null);
    try {
      await call();
      setNotice(message);
      await Promise.all(lists.map((list) => list.reload()));
      badge.refresh();
    } catch (failure) {
      setActionError(errorMessages(failure)[0] ?? t('Friends_ActionFailed'));
      lists.forEach((list) => list.reload());
    } finally {
      setBusyId(null);
    }
  }

  const accept = (request) => run(request.id,
    () => apiFetch(`/api/friends/requests/${request.id}/accept`, { method: 'POST' }),
    t('Friends_Accepted', request.email), [received, friends]);

  const decline = (request) => run(request.id,
    () => apiFetch(`/api/friends/requests/${request.id}/decline`, { method: 'POST' }),
    t('Friends_Declined', request.email), [received]);

  const cancel = (request) => run(request.id,
    () => apiFetch(`/api/friends/${request.id}`, { method: 'DELETE' }),
    t('Friends_Cancelled', request.email), [sent]);

  async function remove() {
    if (!removing || busyId) return;
    setBusyId(removing.id);
    setRemoveError(null);
    setNotice(null);
    try {
      await apiFetch(`/api/friends/${removing.id}`, { method: 'DELETE' });
      setNotice(t('Friends_Removed', removing.email));
      setRemoving(null);
      await friends.reload();
    } catch (failure) {
      setRemoveError(errorMessages(failure)[0] ?? t('Friends_ActionFailed'));
    } finally {
      setBusyId(null);
    }
  }

  const title = <h1 className="ap-h1">{t('Friends_Title')}</h1>;
  const lists = [friends, received, sent];
  if (lists.some((list) => list.error)) {
    return <div className="ap-main">{title}<LoadError onRetry={() => lists.forEach((list) => list.error && list.reload())} /></div>;
  }
  if (!friends.list || !received.data || !sent.data) {
    return <div className="ap-main" aria-busy="true">{title}<p className="ap-muted" role="status">{t('App_Loading')}</p></div>;
  }

  return (
    <div className="ap-main entry-list-page friends-page">
      <div className="ap-top">
        <div>
          {title}
          <p className="ap-sub">{t('Friends_Intro')}</p>
        </div>
      </div>
      {notice && <StatusAlert kind="ok" style={{ marginBottom: 24 }}>{notice}</StatusAlert>}
      {actionError && <StatusAlert kind="err" style={{ marginBottom: 24 }}>{actionError}</StatusAlert>}

      <section className="ap-card friends-add" aria-labelledby="friends-add-title">
        <h2 id="friends-add-title" className="ap-h2">{t('Friends_Add_Title')}</h2>
        <p id="friend-email-hint" className="ap-muted friends-add-hint">{t('Friends_Add_Hint')}</p>
        <form className="friends-add-form" onSubmit={sendRequest} noValidate>
          <Field id="friend-email" label={t('Friends_Email')} error={emailError}>
            <input {...described('friend-email', emailError, true)} className="ap-input" type="email" autoComplete="off"
              inputMode="email" maxLength={256} value={email} onChange={(event) => setEmail(event.target.value)} />
          </Field>
          <button type="submit" className="ap-btn ap-btn-main" disabled={sending}>
            {t(sending ? 'Friends_Sending' : 'Friends_Send')}
          </button>
        </form>
      </section>

      <RequestSection id="received" title={t('Friends_Received_Title')} empty={t('Friends_Received_Empty')}
        list={received} dateLabel={t('Friends_Col_ReceivedOn')} date={date}
        actions={(request) => (
          <>
            <button type="button" className="ap-btn ap-btn-main ap-btn-sm" disabled={Boolean(busyId)} onClick={() => accept(request)}>
              {t('Friends_Accept')}<span className="ap-sr"> {request.email}</span>
            </button>
            <button type="button" className="ap-link ap-link-danger" disabled={Boolean(busyId)} onClick={() => decline(request)}>
              {t('Friends_Decline')}<span className="ap-sr"> {request.email}</span>
            </button>
          </>
        )} />

      <RequestSection id="sent" title={t('Friends_Sent_Title')} empty={t('Friends_Sent_Empty')}
        list={sent} dateLabel={t('Friends_Col_SentOn')} date={date}
        actions={(request) => (
          <button type="button" className="ap-link ap-link-danger" disabled={Boolean(busyId)} onClick={() => cancel(request)}>
            {t('Friends_CancelRequest')}<span className="ap-sr"> {request.email}</span>
          </button>
        )} />

      <section className="friends-section" aria-labelledby="friends-list-title">
        <SectionTitle id="friends-list-title" title={t('Friends_List_Title')} count={friends.list.totalCount} />
        {friends.list.totalCount === 0 ? (
          <div className="ap-empty"><p>{t('Friends_List_Empty')}</p></div>
        ) : (
          <>
            <div className="ap-tablebox">
              <table className="ap-table m-cards">
                <caption className="ap-sr">{t('Friends_List_Title')}</caption>
                <thead>
                  <tr>
                    <th scope="col">{t('Friends_Email')}</th>
                    <th scope="col">{t('Friends_Col_Since')}</th>
                    <th scope="col"><span className="ap-sr">{t('Entry_Col_Actions')}</span></th>
                  </tr>
                </thead>
                <tbody>
                  {friends.list.items.map((friend) => (
                    <tr key={friend.id}>
                      <td className="friends-email">{friend.email}</td>
                      <td data-label={t('Friends_Col_Since')}>{date(friend.since)}</td>
                      <td className="m-r">
                        <div className="table-actions entry-row-actions">
                          <Link to={`/messages/${friend.userId}`} className="ap-btn ap-btn-line ap-btn-sm">
                            {t('Messages_Write')}<span className="ap-sr"> {friend.email}</span>
                          </Link>
                          <button type="button" className="ap-link ap-link-danger" disabled={Boolean(busyId)}
                            onClick={() => { setRemoveError(null); setRemoving(friend); }}>
                            {t('Friends_Remove')}<span className="ap-sr"> {friend.email}</span>
                          </button>
                        </div>
                      </td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
            <Pagination page={friends.page} pageSize={PAGE_SIZE} totalCount={friends.list.totalCount}
              shown={friends.list.items.length} onChange={friends.setPage} />
          </>
        )}
      </section>

      <ConfirmDialog open={Boolean(removing)} busy={Boolean(busyId)}
        title={removing ? t('Friends_Remove_Title', removing.email) : ''}
        onCancel={() => setRemoving(null)} onConfirm={remove}>
        <p>{t('Friends_Remove_Text')}</p>
        {removeError && <p className="ap-err" role="alert">{removeError}</p>}
      </ConfirmDialog>
    </div>
  );
}

function SectionTitle({ id, title, count }) {
  return (
    <h2 id={id} className="ap-h2 friends-section-title">
      {title}
      {count > 0 && <span className="ap-tag ap-tag-info">{count}</span>}
    </h2>
  );
}

function RequestSection({ id, title, empty, list, dateLabel, date, actions }) {
  const { t } = useTexts();
  const { items, totalCount } = list.data;
  return (
    <section className="friends-section" aria-labelledby={`friends-${id}-title`}>
      <SectionTitle id={`friends-${id}-title`} title={title} count={totalCount} />
      {totalCount === 0 ? (
        <p className="ap-muted">{empty}</p>
      ) : (
        <>
          <div className="ap-tablebox">
            <table className="ap-table m-cards">
              <caption className="ap-sr">{title}</caption>
              <thead>
                <tr>
                  <th scope="col">{t('Friends_Email')}</th>
                  <th scope="col">{dateLabel}</th>
                  <th scope="col"><span className="ap-sr">{t('Entry_Col_Actions')}</span></th>
                </tr>
              </thead>
              <tbody>
                {items.map((request) => (
                  <tr key={request.id}>
                    <td className="friends-email">{request.email}</td>
                    <td data-label={dateLabel}>{date(request.createdAt)}</td>
                    <td className="m-r"><div className="table-actions entry-row-actions">{actions(request)}</div></td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <Pagination page={list.page} pageSize={REQUESTS_PAGE_SIZE} totalCount={totalCount}
            shown={items.length} onChange={list.setPage} />
        </>
      )}
    </section>
  );
}
