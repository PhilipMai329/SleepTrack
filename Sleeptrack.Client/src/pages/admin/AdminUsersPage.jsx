// Comptes dans l'administration.
import { useState } from 'react';
import { Link } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useTexts } from '../../i18n/TextsContext.jsx';
import LoadError from '../../components/LoadError.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import Pagination from '../../components/Pagination.jsx';
import ListFilters from '../../components/ListFilters.jsx';
import { usePagedList } from '../../lib/usePagedList.js';
import { options } from '../../lib/listFilters.js';
import { PAGE_SIZE } from '../../lib/listQuery.js';
import { errorMessages } from '../../lib/apiErrors.js';
import { apiDate, mediumDate } from '../../format.js';
import { ROLES } from './admin.js';
import { Icon, Loading } from './AdminUi.jsx';

export const USER_FILTERS = [
  { name: 'courriel', api: 'email', type: 'text', label: 'Filters_Email', maxLength: 256 },
  { name: 'role', api: 'role', type: 'select', label: 'AdminUsers_Col_Role', options: options(ROLES, (role) => `Role_${role}`) },
  { name: 'verrouille', api: 'locked', type: 'select', label: 'AdminUsers_Col_Status',
    options: [{ value: 'true', label: 'AdminUsers_Status_Locked' }, { value: 'false', label: 'AdminUsers_Status_Active' }] }
];

export default function AdminUsersPage() {
  const { t } = useTexts();
  const page = usePagedList('/api/admin/users', USER_FILTERS);

  const title = <h1 className="ap-h1">{t('AdminUsers_Title')}</h1>;
  if (page.error) return <div className="ap-main">{title}<LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <Loading>{title}</Loading>;

  const replace = (user) =>
    page.setData({ ...page.data, items: page.data.items.map((item) => (item.id === user.id ? user : item)) });
  return (
    <div className="ap-main">
      <div className="ap-top">{title}</div>
      <ListFilters key={JSON.stringify(page.values)} filters={USER_FILTERS} values={page.values} onApply={page.setFilters} />
      <Accounts users={page.data.items} total={page.data.totalCount} onChange={replace} />
      <Pagination page={page.page} pageSize={PAGE_SIZE} totalCount={page.data.totalCount} shown={page.data.items.length} onChange={page.setPage} />
    </div>
  );
}

function Accounts({ users, total, onChange }) {
  const { t, language } = useTexts();
  const [message, setMessage] = useState(null);
  const [busyId, setBusyId] = useState(null);

  async function send(user, path, body, success) {
    setBusyId(user.id);
    try {
      const updated = await apiFetch(`/api/admin/users/${user.id}/${path}`, { method: 'PUT', body });
      onChange(updated);
      setMessage(success(updated));
    } catch (failure) {
      setMessage({ kind: 'err', title: t('AdminUsers_Failed'), text: errorMessages(failure)[0] ?? t('AdminUsers_FailedText') });
    } finally {
      setBusyId(null);
    }
  }

  const changeRole = (user, role) =>
    send(user, 'role', { role }, (updated) => ({ kind: 'ok', title: t('AdminUsers_RoleChanged', updated.email, updated.roleLabel) }));

  function setLocked(user, locked) {
    return send(user, 'lock', { locked }, (updated) =>
      locked
        ? { kind: 'ok', title: t('AdminUsers_Locked', updated.email), text: t('AdminUsers_LockedText'), undo: () => setLocked(updated, false) }
        : { kind: 'ok', title: t('AdminUsers_Unlocked', updated.email), text: t('AdminUsers_UnlockedText') }
    );
  }

  return (
    <section aria-labelledby="au-c">
      {message && (
        <StatusAlert kind={message.kind} style={{ marginBottom: 24 }}>
          <p style={{ fontWeight: 600 }}>{message.title}</p>
          {message.text && <p style={{ marginTop: 2 }}>{message.text}</p>}
          {message.undo && (
            <button type="button" className="ap-link" style={{ background: 'none', border: 0, padding: 0, font: 'inherit', fontWeight: 600, color: 'var(--accent)', textDecoration: 'underline', cursor: 'pointer' }} onClick={message.undo}>
              {t('AdminUsers_Undo')}
            </button>
          )}
        </StatusAlert>
      )}
      <h2 id="au-c" className="ap-h2 ad-h2">
        {t('AdminUsers_Accounts')} <span className="ap-muted ad-count">· {total}</span>
      </h2>
      <p className="ap-help" style={{ margin: '-8px 0 16px' }}>{t('AdminUsers_RoleHelp')}</p>
      {users.length === 0 ? (
        <div className="ap-empty"><p>{t('Filters_NoResults')}</p></div>
      ) : (
      <div className="ap-tablebox" style={{ overflow: 'hidden' }}>
        <table className="ap-table ad-users">
          <thead>
            <tr>
              <th scope="col">{t('AdminUsers_Col_User')}</th>
              <th scope="col">{t('AdminUsers_Col_Role')}</th>
              <th scope="col">{t('AdminUsers_Col_Status')}</th>
              <th scope="col" className="ap-num">{t('AdminUsers_Col_Credits')}</th>
              <th scope="col" className="ap-num">{t('AdminUsers_Col_Reports')}</th>
              <th scope="col">{t('AdminUsers_Col_Registered')}</th>
              <th scope="col"><span className="ap-sr">{t('AdminUsers_Col_Lock')}</span></th>
            </tr>
          </thead>
          <tbody>
            {users.map((user) => (
              <tr key={user.id}>
                <td>
                  <span className="ad-email" title={user.email}>{user.email}</span>
                  <span className="ap-small ad-user-links">
                    <Link to={`/admin/transactions?utilisateur=${user.id}`}>{t('AdminUsers_Transactions_Title')}<span className="ap-sr"> {user.email}</span></Link>
                    {' · '}
                    <Link to={`/admin/rapports?utilisateur=${user.id}`}>{t('AdminUsers_Reports_Title')}<span className="ap-sr"> {user.email}</span></Link>
                  </span>
                </td>
                <td data-l={t('AdminUsers_Col_Role')}>
                  {user.isCurrentUser ? (
                    <span>{user.roleLabel} <span className="ap-muted">{t('AdminUsers_You')}</span></span>
                  ) : (
                    <div className="ad-inline">
                      <label className="ap-sr" htmlFor={`role-${user.id}`}>{t('AdminUsers_RoleOf', user.email)}</label>
                      <select id={`role-${user.id}`} value={user.role} disabled={busyId === user.id} onChange={(event) => changeRole(user, event.target.value)}>
                        {ROLES.map((role) => <option key={role} value={role}>{t(`Role_${role}`)}</option>)}
                      </select>
                    </div>
                  )}
                </td>
                <td data-l={t('AdminUsers_Col_Status')}>
                  {user.isLocked ? (
                    <span className="ap-tag ap-tag-warn"><Icon name="lock" size={14} />&nbsp;{t('AdminUsers_Status_Locked')}</span>
                  ) : (
                    <span className="ap-tag ap-tag-ok">{t('AdminUsers_Status_Active')}</span>
                  )}
                </td>
                <td className="ap-num" data-l={t('AdminUsers_Col_Credits')}>{user.creditBalance}</td>
                <td className="ap-num" data-l={t('AdminUsers_Col_Reports')}>{user.reportCount}</td>
                <td data-l={t('AdminUsers_Col_Registered')}>{mediumDate(apiDate(user.createdAt), language)}</td>
                <td>
                  {user.isCurrentUser ? (
                    <span className="ap-muted ap-small">{t('AdminUsers_OwnAccount')}</span>
                  ) : (
                    <button
                      type="button"
                      className="ap-btn ap-btn-line"
                      style={{ minHeight: 40, minWidth: 132, padding: '0 14px', fontSize: 14 }}
                      disabled={busyId === user.id}
                      onClick={() => setLocked(user, !user.isLocked)}
                    >
                      {t(user.isLocked ? 'AdminUsers_Unlock' : 'AdminUsers_Lock')}
                      <span className="ap-sr"> {user.email}</span>
                    </button>
                  )}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      )}
    </section>
  );
}
