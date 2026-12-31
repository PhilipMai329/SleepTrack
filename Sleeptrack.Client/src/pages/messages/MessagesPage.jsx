// Page Messages.
import { useEffect, useLayoutEffect, useRef, useState } from 'react';
import { Link, NavLink, useParams } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { MESSAGE_MAX_LENGTH, MESSAGES_PAGE_SIZE, messagesApi } from '../../api/messages.js';
import { useChat } from '../../components/ChatContext.jsx';
import LoadError from '../../components/LoadError.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import { useTexts } from '../../i18n/TextsContext.jsx';
import { errorMessages } from '../../lib/apiErrors.js';
import { usePageData } from '../../lib/usePageData.js';

export function mergeMessages(current, added) {
  const byId = new Map(current.map((message) => [message.id, message]));
  added.forEach((message) => byId.set(message.id, message));
  return [...byId.values()].sort((a, b) => new Date(a.sentAt) - new Date(b.sentAt));
}

export default function MessagesPage() {
  const { t } = useTexts();
  const { friendId } = useParams();
  const { unread } = useChat();
  const friends = usePageData(() => apiFetch('/api/friends?page=1&pageSize=100'));

  const title = <h1 className="ap-h1">{t('Messages_Title')}</h1>;
  if (friends.error) return <div className="ap-main">{title}<LoadError onRetry={friends.reload} /></div>;
  if (!friends.data) return <div className="ap-main" aria-busy="true">{title}<p className="ap-muted" role="status">{t('App_Loading')}</p></div>;

  const list = friends.data.items;
  const friend = list.find((item) => item.userId === friendId);

  if (list.length === 0) {
    return (
      <div className="ap-main">
        {title}
        <div className="ap-empty">
          <p>{t('Messages_NoFriends')}</p>
          <Link to="/amis" className="ap-btn ap-btn-main">{t('Messages_FindFriends')}</Link>
        </div>
      </div>
    );
  }

  return (
    <div className={`ap-main chat-page${friendId ? ' chat-page-open' : ''}`}>
      {title}
      <div className="chat-layout">
        <nav className="chat-list ap-card" aria-label={t('Messages_Conversations')}>
          <h2 className="ap-sr">{t('Messages_Conversations')}</h2>
          <ul>
            {list.map((item) => {
              const count = unread.byFriend[item.userId] ?? 0;
              return (
                <li key={item.userId}>
                  <NavLink to={`/messages/${item.userId}`} className="chat-list-item">
                    <span className="hd-ini" aria-hidden="true">{item.email.slice(0, 1)}</span>
                    <span className="chat-list-email">{item.email}</span>
                    {count > 0 && (
                      <span className="nav-badge chat-badge">
                        <span aria-hidden="true">{count}</span>
                        <span className="ap-sr">{t('Messages_UnreadBadge', count)}</span>
                      </span>
                    )}
                  </NavLink>
                </li>
              );
            })}
          </ul>
        </nav>
        <section className="chat-panel ap-card" aria-label={friend ? t('Messages_With', friend.email) : t('Messages_Title')}>
          {!friendId ? (
            <p className="ap-muted chat-placeholder">{t('Messages_Choose')}</p>
          ) : !friend ? (
            <div className="chat-placeholder">
              <p>{t('Messages_NotFound')}</p>
              <Link to="/messages" className="ap-link">{t('Messages_Back')}</Link>
            </div>
          ) : (
            <Conversation key={friend.userId} friend={friend} />
          )}
        </section>
      </div>
    </div>
  );
}

function Conversation({ friend }) {
  const { t, language } = useTexts();
  const chat = useChat();
  const friendId = friend.userId;
  const [messages, setMessages] = useState([]);
  const [page, setPage] = useState(1);
  const [totalCount, setTotalCount] = useState(0);
  const [state, setState] = useState({ loading: true, error: null, older: false });
  const [text, setText] = useState('');
  const [sending, setSending] = useState(false);
  const [sendError, setSendError] = useState(null);
  const [announce, setAnnounce] = useState('');
  const listRef = useRef(null);
  const scroll = useRef('bottom');
  const time = new Intl.DateTimeFormat(language, { day: 'numeric', month: 'short', hour: '2-digit', minute: '2-digit' });

  async function markRead() {
    try {
      await messagesApi.markRead(friendId);
    } finally {
      chat.refreshUnread();
    }
  }

  async function loadFirstPage() {
    setState({ loading: true, error: null, older: false });
    try {
      const result = await messagesApi.history(friendId, 1);
      scroll.current = 'bottom';
      setMessages(mergeMessages([], result.items));
      setTotalCount(result.totalCount);
      setPage(1);
      setState({ loading: false, error: null, older: false });
      markRead().catch(() => {});
    } catch (error) {
      setState({ loading: false, error, older: false });
    }
  }

  useEffect(() => {
    chat.setOpenConversation(friendId);
    loadFirstPage();
    return () => chat.setOpenConversation(null);
  }, [friendId]);

  useEffect(() => chat.subscribe((message) => {
    const inConversation = message.senderId === friendId || message.recipientId === friendId;
    if (!inConversation) return;
    scroll.current = 'bottom';
    setMessages((current) => mergeMessages(current, [message]));
    if (message.senderId === friendId) {
      setAnnounce(t('Messages_NewFrom', friend.email, message.text));
      markRead().catch(() => {});
    }
  }), [friendId, chat.subscribe]);

  useLayoutEffect(() => {
    const box = listRef.current;
    if (!box) return;
    if (scroll.current === 'bottom') box.scrollTop = box.scrollHeight;
    else if (typeof scroll.current === 'number') box.scrollTop = box.scrollHeight - scroll.current;
    scroll.current = null;
  }, [messages]);

  async function loadOlder() {
    if (state.older) return;
    setState((current) => ({ ...current, older: true }));
    try {
      const result = await messagesApi.history(friendId, page + 1);
      scroll.current = listRef.current ? listRef.current.scrollHeight - listRef.current.scrollTop : null;
      setMessages((current) => mergeMessages(current, result.items));
      setTotalCount(result.totalCount);
      setPage(page + 1);
      setState((current) => ({ ...current, older: false }));
    } catch {
      setState((current) => ({ ...current, older: false }));
      setSendError(t('Messages_LoadOlderFailed'));
    }
  }

  async function send(event) {
    event?.preventDefault();
    const clean = text.trim();
    if (sending) return;
    if (!clean) { setSendError(t('Messages_Error_Empty')); return; }
    if (clean.length > MESSAGE_MAX_LENGTH) { setSendError(t('Messages_Error_TooLong', MESSAGE_MAX_LENGTH)); return; }
    setSending(true);
    setSendError(null);
    try {
      const sent = await messagesApi.send(friendId, clean);
      scroll.current = 'bottom';
      if (sent?.id) {
        setMessages((current) => mergeMessages(current, [sent]));
      }
      setText('');
    } catch (failure) {
      setSendError(failure?.status === 403 ? t('Messages_Error_NotFriend') : errorMessages(failure)[0] ?? t('Messages_SendFailed'));
    } finally {
      setSending(false);
    }
  }

  function onKeyDown(event) {
    if (event.key === 'Enter' && !event.shiftKey && !event.nativeEvent.isComposing) send(event);
  }

  if (state.error) return <LoadError onRetry={loadFirstPage} />;

  return (
    <>
      <header className="chat-head">
        <Link to="/messages" className="ap-link chat-back">‹ {t('Messages_Back')}</Link>
        <h2 className="ap-h2">{friend.email}</h2>
        {chat.status !== 'connected' && <span className="ap-tag ap-tag-warn">{t(`Messages_Status_${chat.status}`)}</span>}
      </header>

      <div className="chat-messages" ref={listRef}>
        {state.loading ? (
          <p className="ap-muted" role="status">{t('App_Loading')}</p>
        ) : (
          <>
            {page * MESSAGES_PAGE_SIZE < totalCount && (
              <div className="chat-older">
                <button type="button" className="ap-btn ap-btn-line ap-btn-sm" disabled={state.older} onClick={loadOlder}>
                  {t(state.older ? 'App_Loading' : 'Messages_Older')}
                </button>
              </div>
            )}
            {messages.length === 0 && <p className="ap-muted chat-placeholder">{t('Messages_Empty')}</p>}
            <ol className="chat-thread">
              {messages.map((message) => {
                const mine = message.senderId !== friendId;
                return (
                  <li key={message.id} className={mine ? 'chat-msg chat-msg-mine' : 'chat-msg'}>
                    <span className="ap-sr">{mine ? t('Messages_You') : friend.email} : </span>
                    <p>{message.text}</p>
                    <time dateTime={message.sentAt}>{time.format(new Date(message.sentAt))}</time>
                  </li>
                );
              })}
            </ol>
          </>
        )}
      </div>
      <p className="ap-sr" aria-live="polite" role="status">{announce}</p>

      <form className="chat-form" onSubmit={send} noValidate>
        <label htmlFor="chat-text" className="ap-sr">{t('Messages_Write_Label', friend.email)}</label>
        <textarea id="chat-text" className="ap-input" rows={2} value={text} placeholder={t('Messages_Placeholder')}
          aria-invalid={sendError ? 'true' : undefined} aria-describedby="chat-count chat-error"
          onChange={(event) => { setText(event.target.value); setSendError(null); }} onKeyDown={onKeyDown} />
        <div className="chat-form-row">
          <span id="chat-count" className={`ap-muted chat-count${text.length > MESSAGE_MAX_LENGTH ? ' chat-count-over' : ''}`}>
            {t('Messages_Count', text.length, MESSAGE_MAX_LENGTH)}
          </span>
          <button type="submit" className="ap-btn ap-btn-main ap-btn-sm" disabled={sending}>{t(sending ? 'Friends_Sending' : 'Messages_Send')}</button>
        </div>
        <div id="chat-error">{sendError && <StatusAlert kind="err">{sendError}</StatusAlert>}</div>
      </form>
    </>
  );
}
