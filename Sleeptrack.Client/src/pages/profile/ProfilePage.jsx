// Page Profil.
import { useMemo, useState } from 'react';
import { Link, useNavigate } from 'react-router';
import { apiFetch } from '../../api/client.js';
import { useAuth } from '../../auth/AuthContext.jsx';
import { useTexts } from '../../i18n/TextsContext.jsx';
import StatusAlert from '../../components/StatusAlert.jsx';
import LoadError from '../../components/LoadError.jsx';
import { usePageData } from '../../lib/usePageData.js';
import { errorMessages, fieldErrors } from '../../lib/apiErrors.js';
import { downloadFile } from '../../lib/download.js';
import { apiDate, fullDate } from '../../format.js';

export default function ProfilePage() {
  const { t, language: lang } = useTexts();
  const page = usePageData(() => apiFetch('/api/users/me'));

  if (page.error) return <div className="ap-main"><h1 className="ap-h1">{t('Profile_Title')}</h1><LoadError onRetry={page.reload} /></div>;
  if (!page.data) return <div className="ap-main" aria-busy="true"><h1 className="ap-h1">{t('Profile_Title')}</h1></div>;

  return (
    <div className="ap-main">
      <h1 className="ap-h1">{t('Profile_Title')}</h1>
      <p className="ap-sub">{t('Profile_Account', page.data.email, fullDate(apiDate(page.data.createdAt), lang))}</p>
      <DetailsForm user={page.data} onSaved={page.setData} />
      <section aria-labelledby="profile-security-title" style={{ marginTop: 48 }}>
        <h2 id="profile-security-title" className="ap-h2" style={{ marginBottom: 16 }}>{t('Profile_Security_Title')}</h2>
        {!page.data.hasPassword && <GooglePasswordNotice email={page.data.email} />}
        <div className="ap-grid2">
          <PasswordForm />
          <TwoFactorCard />
        </div>
      </section>
      <section aria-labelledby="profile-data-title" style={{ marginTop: 48 }}>
        <h2 id="profile-data-title" className="ap-h2" style={{ marginBottom: 16 }}>{t('Profile_Data_Title')}</h2>
        <div className="ap-grid2">
          <ExportCard />
          <DeleteCard />
        </div>
      </section>
    </div>
  );
}

function GooglePasswordNotice({ email }) {
  const { t } = useTexts();
  const [message, setMessage] = useState(null);
  const [busy, setBusy] = useState(false);

  async function sendLink() {
    setBusy(true);
    try {
      const response = await apiFetch('/api/auth/forgot-password', { method: 'POST', body: { email } });
      setMessage(response.message);
    } catch (error) {
      setBusy(false);
      setMessage(error.status === 0 ? t('Login_Error_Network') : errorMessages(error)[0] ?? t('Register_Error_Generic'));
    }
  }

  return (
    <div className="ap-alert ap-alert-info" role="note" style={{ marginBottom: 16 }}>
      <div>
        <p>{t('Profile_GoogleNoPassword')}</p>
        <button type="button" className="ap-btn ap-btn-soft ap-btn-sm" style={{ marginTop: 8 }} onClick={sendLink} disabled={busy}>
          {t('Profile_GoogleSetPassword')}
        </button>
        <p role="status" style={{ marginTop: 8 }}>{message ?? ''}</p>
      </div>
    </div>
  );
}

function zoneLabel(zone) {
  try {
    const part = new Intl.DateTimeFormat('en', { timeZone: zone, timeZoneName: 'shortOffset' })
      .formatToParts(new Date())
      .find((item) => item.type === 'timeZoneName');
    const offset = part ? part.value.replace('GMT', '').replace('-', '−') : '';
    return `${zone} (UTC${offset})`;
  } catch {
    return zone;
  }
}

function Field({ id, label, error, hint, children }) {
  return (
    <div className="ap-field">
      <label htmlFor={id}>{label}</label>
      {hint && <p id={`${id}-hint`} className="ap-help">{hint}</p>}
      {children}
      {error && <span id={`${id}-error`} className="ap-err">{error}</span>}
    </div>
  );
}

const described = (id, error, hint) => ({
  id,
  'aria-invalid': error ? 'true' : undefined,
  'aria-describedby': [hint && `${id}-hint`, error && `${id}-error`].filter(Boolean).join(' ') || undefined
});

function DetailsForm({ user, onSaved }) {
  const { t } = useTexts();
  const [form, setForm] = useState({
    dateOfBirth: user.dateOfBirth,
    timeZone: user.timeZone,
    targetSleepHours: String(user.targetSleepHours),
    goal: user.goal ?? ''
  });
  const [state, setState] = useState({ busy: false, error: null, saved: false });
  const zones = useMemo(() => {
    const all = typeof Intl.supportedValuesOf === 'function' ? Intl.supportedValuesOf('timeZone') : [];
    return all.includes(user.timeZone) ? all : [user.timeZone, ...all];
  }, [user.timeZone]);
  const fields = fieldErrors(state.error);
  const set = (name) => (event) => setForm({ ...form, [name]: event.target.value });

  async function submit(event) {
    event.preventDefault();
    setState({ busy: true, error: null, saved: false });
    try {
      const saved = await apiFetch('/api/users/me', {
        method: 'PUT',
        body: { ...form, targetSleepHours: form.targetSleepHours === '' ? null : Number(form.targetSleepHours), goal: form.goal || null }
      });
      onSaved(saved);
      setState({ busy: false, error: null, saved: true });
    } catch (error) {
      setState({ busy: false, error, saved: false });
    }
  }

  const general = state.error && Object.keys(fields).length === 0 ? errorMessages(state.error)[0] ?? t('Profile_Error_Generic') : null;

  return (
    <section className="ap-card" aria-labelledby="profile-details-title" style={{ marginTop: 32 }}>
      <h2 id="profile-details-title" className="ap-h2">{t('Profile_Details_Title')}</h2>
      <form onSubmit={submit} className="ap-form" style={{ marginTop: 24 }} noValidate>
        {state.saved && <StatusAlert kind="ok">{t('Profile_Success')}</StatusAlert>}
        {general && <StatusAlert kind="err">{general}</StatusAlert>}
        <div className="ap-grid2" style={{ gap: 20 }}>
          <Field id="profile-birth" label={t('Account_DateOfBirth')} error={fields.dateOfBirth}>
            <input type="date" className="ap-input" required value={form.dateOfBirth} onChange={set('dateOfBirth')} {...described('profile-birth', fields.dateOfBirth)} />
          </Field>
          <Field id="profile-zone" label={t('Account_TimeZone')} error={fields.timeZone}>
            <select className="ap-input" required value={form.timeZone} onChange={set('timeZone')} {...described('profile-zone', fields.timeZone)}>
              {zones.map((zone) => <option key={zone} value={zone}>{zoneLabel(zone)}</option>)}
            </select>
          </Field>
          <Field id="profile-target" label={t('Account_TargetSleepHours')} error={fields.targetSleepHours} hint={t('Profile_Target_Hint')}>
            <input type="number" min="3" max="14" step="0.25" inputMode="decimal" className="ap-input" required value={form.targetSleepHours} onChange={set('targetSleepHours')} {...described('profile-target', fields.targetSleepHours, true)} />
          </Field>
          <Field id="profile-goal" label={t('Account_Goal')} error={fields.goal}>
            <input type="text" maxLength="500" className="ap-input" placeholder={t('Account_GoalPlaceholder')} value={form.goal} onChange={set('goal')} {...described('profile-goal', fields.goal)} />
          </Field>
        </div>
        <div><button className="ap-btn ap-btn-main" type="submit" disabled={state.busy}>{t('Profile_Save')}</button></div>
      </form>
    </section>
  );
}

function PasswordForm() {
  const { t } = useTexts();
  const auth = useAuth();
  const empty = { currentPassword: '', newPassword: '', confirm: '' };
  const [form, setForm] = useState(empty);
  const [state, setState] = useState({ busy: false, error: null, mismatch: false, saved: false });
  const fields = fieldErrors(state.error);
  const set = (name) => (event) => setForm({ ...form, [name]: event.target.value });

  async function submit(event) {
    event.preventDefault();
    if (form.newPassword !== form.confirm) {
      setState({ busy: false, error: null, mismatch: true, saved: false });
      return;
    }
    setState({ busy: true, error: null, mismatch: false, saved: false });
    try {
      const session = await apiFetch('/api/users/me/password', {
        method: 'PUT',
        body: { currentPassword: form.currentPassword, newPassword: form.newPassword }
      });
      auth.setSession(session);
      setForm(empty);
      setState({ busy: false, error: null, mismatch: false, saved: true });
    } catch (error) {
      setForm({ ...form, currentPassword: '' });
      setState({ busy: false, error, mismatch: false, saved: false });
    }
  }

  const mismatch = state.mismatch ? t('Account_ConfirmNewPassword_Compare') : null;

  return (
    <div className="ap-card" role="region" aria-labelledby="password-title">
      <h3 id="password-title" className="ap-h3">{t('Profile_Password_Title')}</h3>
      <form onSubmit={submit} className="ap-form" style={{ marginTop: 20, gap: 20 }} noValidate>
        {state.saved && <StatusAlert kind="ok">{t('Profile_Password_Success')}</StatusAlert>}
        <Field id="password-current" label={t('Account_CurrentPassword')} error={fields.currentPassword}>
          <input type="password" autoComplete="current-password" maxLength="100" className="ap-input" required value={form.currentPassword} onChange={set('currentPassword')} {...described('password-current', fields.currentPassword)} />
        </Field>
          <Field id="password-new" label={t('Account_NewPassword')} error={fields.newPassword} hint={t('Profile_Password_Hint')}>
            <input type="password" autoComplete="new-password" maxLength="100" className="ap-input" required value={form.newPassword} onChange={set('newPassword')} {...described('password-new', fields.newPassword, true)} />
          </Field>
          <Field id="password-confirm" label={t('Account_ConfirmNewPassword')} error={mismatch}>
            <input type="password" autoComplete="new-password" maxLength="100" className="ap-input" required value={form.confirm} onChange={set('confirm')} {...described('password-confirm', mismatch)} />
          </Field>
        <div><button className="ap-btn ap-btn-line" type="submit" disabled={state.busy}>{t('Profile_Password_Submit')}</button></div>
      </form>
    </div>
  );
}

function TwoFactorCard() {
  const { t, language: lang } = useTexts();
  const navigate = useNavigate();
  const status = usePageData(() => apiFetch('/api/users/me/2fa'));
  const [action, setAction] = useState(null);
  const [password, setPassword] = useState('');
  const [state, setState] = useState({ busy: false, error: null, disabled: false });
  const fields = fieldErrors(state.error);
  const general = state.error && !fields.password ? errorMessages(state.error)[0] ?? t('Common_LoadError') : null;

  function choose(next) {
    setAction(next);
    setPassword('');
    setState({ busy: false, error: null, disabled: false });
  }

  async function submit(event) {
    event.preventDefault();
    setState({ busy: true, error: null, disabled: false });
    try {
      if (action === 'codes') {
        const response = await apiFetch('/api/users/me/2fa/recovery-codes', { method: 'POST', body: { password } });
        navigate('/profil/codes-recuperation', { state: { codes: response.recoveryCodes } });
        return;
      }
      status.setData(await apiFetch('/api/users/me/2fa/disable', { method: 'POST', body: { password } }));
      setAction(null);
      setState({ busy: false, error: null, disabled: true });
    } catch (error) {
      setPassword('');
      setState({ busy: false, error, disabled: false });
    }
  }

  const data = status.data;
  return (
    <div className="ap-card" role="region" aria-labelledby="profile-2fa-title">
      <div className="ap-row" style={{ justifyContent: 'space-between' }}>
        <h3 id="profile-2fa-title" className="ap-h3">{t('TwoFactor_Title')}</h3>
        {data && (data.enabled ? (
          <span className="ap-tag ap-tag-ok">
            <svg width="14" height="14" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M12 3 5 6v5c0 4.5 3 8.5 7 10 4-1.5 7-5.5 7-10V6Z" /><path d="m9 12 2 2 4-4" /></svg>
            &nbsp;{t('TwoFactor_On')}
          </span>
        ) : (
          <span className="ap-tag">{t('TwoFactor_Off')}</span>
        ))}
      </div>
      {status.error && <LoadError onRetry={status.reload} />}
      {state.disabled && <StatusAlert kind="ok" style={{ marginTop: 16 }}>{t('TwoFactor_Disabled_Done')}</StatusAlert>}
      {data && !data.enabled && (
        <>
          <p className="ap-muted" style={{ margin: '12px 0 0' }}>{t('TwoFactor_Off_Text')}</p>
          <Link to="/profil/double-authentification" className="ap-btn ap-btn-main ap-btn-sm" style={{ marginTop: 20 }}>{t('TwoFactor_Enable_Title')}</Link>
        </>
      )}
      {data?.enabled && (
        <>
          <p className="ap-muted" style={{ margin: '12px 0 0' }}>
            {t('TwoFactor_On_Text', fullDate(apiDate(data.enabledAt), lang), data.recoveryCodesLeft, data.recoveryCodesTotal)}
          </p>
          {action ? (
            <form onSubmit={submit} className="ap-form" style={{ marginTop: 20, gap: 16 }} noValidate>
              {general && <StatusAlert kind="err">{general}</StatusAlert>}
              <Field id="tf-password" label={t('Account_CurrentPassword')} error={fields.password} hint={t(action === 'codes' ? 'TwoFactor_Confirm_Codes' : 'TwoFactor_Confirm_Disable')}>
                <input type="password" autoComplete="current-password" maxLength="100" className="ap-input" required value={password} onChange={(event) => setPassword(event.target.value)} {...described('tf-password', fields.password, true)} />
              </Field>
              <div className="ap-row">
                <button type="submit" className={`ap-btn ap-btn-sm ${action === 'codes' ? 'ap-btn-main' : 'ap-btn-danger'}`} disabled={state.busy}>
                  {t(action === 'codes' ? 'TwoFactor_NewCodes' : 'TwoFactor_Disable')}
                </button>
                <button type="button" className="ap-btn ap-btn-line ap-btn-sm" onClick={() => choose(null)}>{t('Common_Cancel')}</button>
              </div>
            </form>
          ) : (
            <div className="ap-row" style={{ marginTop: 20 }}>
              <button type="button" className="ap-btn ap-btn-soft ap-btn-sm" onClick={() => choose('codes')}>{t('TwoFactor_NewCodes')}</button>
              <button type="button" className="ap-btn ap-btn-line ap-btn-sm" onClick={() => choose('disable')}>{t('TwoFactor_Disable')}</button>
            </div>
          )}
        </>
      )}
    </div>
  );
}

function ExportCard() {
  const { t } = useTexts();
  const [failed, setFailed] = useState(false);
  const [busy, setBusy] = useState(false);

  async function download(path, fallbackName) {
    setBusy(true);
    setFailed(false);
    try {
      await downloadFile(path, fallbackName);
    } catch {
      setFailed(true);
    }
    setBusy(false);
  }

  const exportJson = () => download('/api/users/me/export', 'sleeptrack-donnees.json');
  const exportCsv = () => download('/api/users/me/export/csv', 'sleeptrack-donnees.zip');

  return (
    <div className="ap-card" role="region" aria-labelledby="profile-export-title">
      <h3 id="profile-export-title" className="ap-h3">{t('Profile_Data_Download_Title')}</h3>
      <p className="ap-muted" style={{ margin: '12px 0 0' }}>{t('Profile_Data_Intro')}</p>
      {failed && <StatusAlert kind="err" style={{ marginTop: 16 }}>{t('Common_LoadError')}</StatusAlert>}
      <div className="ap-row" style={{ marginTop: 20 }}>
        <button type="button" className="ap-btn ap-btn-soft ap-btn-sm" onClick={exportJson} disabled={busy}>
          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M12 4v11M7 10l5 5 5-5M5 20h14" /></svg>
          {t('Profile_Data_Json')}
        </button>
        <button type="button" className="ap-btn ap-btn-soft ap-btn-sm" onClick={exportCsv} disabled={busy}>
          <svg width="18" height="18" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><path d="M12 4v11M7 10l5 5 5-5M5 20h14" /></svg>
          {t('Profile_Data_Csv')}
        </button>
      </div>
    </div>
  );
}

function DeleteCard() {
  const { t } = useTexts();
  const auth = useAuth();
  const navigate = useNavigate();
  const [password, setPassword] = useState('');
  const [state, setState] = useState({ busy: false, error: null });
  const fields = fieldErrors(state.error);
  const general = state.error && !fields.password ? errorMessages(state.error)[0] ?? t('Common_LoadError') : null;

  async function submit(event) {
    event.preventDefault();
    setState({ busy: true, error: null });
    try {
      await apiFetch('/api/users/me', { method: 'DELETE', body: { password } });
      auth.logout();
      navigate('/connexion', { replace: true });
    } catch (error) {
      setPassword('');
      setState({ busy: false, error });
    }
  }

  return (
    <div className="ap-card" style={{ borderColor: 'var(--lav-rose)' }} aria-labelledby="profile-delete-title" role="region">
      <h3 id="profile-delete-title" className="ap-h3">{t('Account_Delete_Title')}</h3>
      <p style={{ margin: '8px 0 0' }}>{t('Account_Delete_Intro')}</p>
      <form onSubmit={submit} className="ap-form" style={{ marginTop: 20, gap: 16 }} noValidate>
        {general && <StatusAlert kind="err">{general}</StatusAlert>}
        <Field id="delete-password" label={t('Account_Delete_Password')} error={fields.password}>
          <input type="password" autoComplete="current-password" maxLength="100" className="ap-input" required value={password} onChange={(event) => setPassword(event.target.value)} {...described('delete-password', fields.password)} />
        </Field>
        <div>
          <button className="ap-btn ap-btn-danger" type="submit" disabled={state.busy}
            style={{ whiteSpace: 'normal', height: 'auto', paddingTop: 10, paddingBottom: 10 }}>{t('Account_Delete_Submit')}</button>
        </div>
      </form>
    </div>
  );
}
