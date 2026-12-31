// Mise en page de l'espace connecté.
import { useEffect, useRef, useState } from 'react';
import { Link, NavLink, Outlet, useLocation, useNavigate } from 'react-router';
import { LANGUAGES } from '../api/client.js';
import { useAuth } from '../auth/AuthContext.jsx';
import { useTexts } from '../i18n/TextsContext.jsx';
import ThemeToggle from './ThemeToggle.jsx';
import Icon from './Icon.jsx';
import ThemedPage from './ThemedPage.jsx';
import ErrorBoundary from './ErrorBoundary.jsx';
import HelpAssistant from './HelpAssistant.jsx';
import { BalanceProvider, useBalance } from './BalanceContext.jsx';
import { FriendRequestsProvider, useFriendRequests } from './FriendRequestsContext.jsx';
import { ChatProvider, useChat } from './ChatContext.jsx';

const NAV_ITEMS = [
  { to: '/tableau-de-bord', label: 'Nav_Dashboard', icon: 'dashboard' },
  { to: '/nuits', label: 'Nav_Nights', icon: 'moon' },
  { to: '/habitudes', label: 'Nav_Habits', icon: 'leaf' },
  { to: '/rapports', label: 'Nav_Reports', icon: 'report' },
  { to: '/credits', label: 'Nav_Credits', icon: 'wallet' },
  { to: '/commandes', label: 'Web_Orders', icon: 'book' },
  { to: '/amis', label: 'Nav_Friends', icon: 'users', badge: 'friends' },
  { to: '/messages', label: 'Nav_Messages', icon: 'chat', badge: 'messages' },
  { to: '/profil', label: 'Nav_Profile', icon: 'user' }
];

const ADMIN_NAV_ITEMS = [
  { to: '/admin/utilisateurs', label: 'AdminUsers_Users_Title', icon: 'users' },
  { to: '/admin/articles', label: 'Common_Articles', icon: 'book' },
  { to: '/admin/materiel', label: 'Common_Equipment', icon: 'lamp' },
  { to: '/admin/transactions', label: 'AdminUsers_Transactions_Title', icon: 'wallet' },
  { to: '/admin/rapports', label: 'AdminUsers_Reports_Title', icon: 'report' },
  { to: '/tableau-de-bord', label: 'Nav_Dashboard', icon: 'dashboard' },
  { to: '/profil', label: 'Nav_Profile', icon: 'user' }
];

function MoonIcon() {
  return (
    <svg width="26" height="26" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true">
      <path d="M20 14.5A8 8 0 1 1 9.5 4a6.5 6.5 0 0 0 10.5 10.5Z" />
    </svg>
  );
}

export function LanguagePicker() {
  const { t, language, setLanguage } = useTexts();
  return (
    <nav className="hd-langs" aria-label={t('Nav_Language')}>
      {LANGUAGES.map((item) => (
        <button
          key={item.code}
          type="button"
          lang={item.code}
          aria-pressed={item.code === language}
          onClick={() => setLanguage(item.code)}
        >
          {item.name}
        </button>
      ))}
    </nav>
  );
}

export function PublicHeader() {
  const { t } = useTexts();
  const { user } = useAuth();
  return (
    <header className="hd-head public-header">
      <div className="hd-wrap">
        <div className="hd-left">
          <Link className="hd-brand" to="/">
            <MoonIcon />
            SleepTrack
          </Link>
        </div>
        <div className="hd-right">
          <nav className="public-links" aria-label={t('Nav_Main')}><Link to="/articles">{t('Common_Articles')}</Link><Link to="/equipement">{t('Common_Equipment')}</Link>{user?.role === 'Administrateur' && <Link to="/admin/utilisateurs">{t('Common_Administration')}</Link>}</nav>
          <ThemeToggle />
          <LanguagePicker />
          <Link className="ap-btn ap-btn-line ap-btn-sm" to={user ? '/tableau-de-bord' : '/connexion'}>{t(user ? 'Common_YourSpace' : 'Common_Login')} <Icon name="arrow" /></Link>
        </div>
      </div>
    </header>
  );
}

export function Footer() {
  const { t } = useTexts();
  return (
    <footer className="ft-foot">
      <div className="ft-wrap">
        <div>
          <Link className="ft-brand" to="/">☾ SleepTrack</Link>
          <p className="ft-line">{t('Footer_Note')}</p>
        </div>
        <nav className="ft-nav" aria-label="SleepTrack">
          <Link to="/articles">{t('Common_Articles')}</Link>
          <Link to="/equipement">{t('Common_Equipment')}</Link>
          <Link to="/confidentialite">{t('Footer_Privacy')}</Link>
          <span>© {new Date().getFullYear()} SleepTrack</span>
        </nav>
      </div>
    </footer>
  );
}

function AccountMenu() {
  const { t, language, setLanguage } = useTexts();
  const { user, logout } = useAuth();
  const navigate = useNavigate();
  const menu = useRef(null);
  const email = user?.email ?? '';
  const shortName = email.includes('@') ? email.slice(0, email.indexOf('@')) : email;

  useEffect(() => {
    function close(event) {
      if (menu.current?.open && !menu.current.contains(event.target)) menu.current.open = false;
    }
    document.addEventListener('click', close);
    return () => document.removeEventListener('click', close);
  }, []);

  function onLogout() {
    logout();
    navigate('/connexion');
  }

  return (
    <details className="hd-acc" ref={menu}>
      <summary aria-label={`${t('Nav_Account')} : ${email}`}>
        <span className="hd-ini" aria-hidden="true">{email.slice(0, 1) || '?'}</span>
        <span className="hd-acc-name">{shortName}</span>
        <svg width="16" height="16" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" aria-hidden="true">
          <path d="m6 9 6 6 6-6" />
        </svg>
      </summary>
      <div className="hd-menu">
        <p>{email}</p>
        <Link to="/profil" onClick={() => { menu.current.open = false; }}>{t('Nav_Profile')}</Link>
        {user?.role === 'Administrateur' && <Link to="/admin/utilisateurs" onClick={() => { menu.current.open = false; }}>{t('Common_Administration')}</Link>}
        <hr />
        <p className="hd-menu-label">{t('Nav_Language')}</p>
        {LANGUAGES.map((item) => (
          <button
            key={item.code}
            type="button"
            lang={item.code}
            aria-current={item.code === language ? 'true' : undefined}
            onClick={() => {
              menu.current.open = false;
              setLanguage(item.code);
            }}
          >
            {item.name}
          </button>
        ))}
        <hr />
        <button type="button" onClick={onLogout}>
          {t('Nav_Logout')}
        </button>
      </div>
    </details>
  );
}

export default function AppLayout() {
  return <BalanceProvider><FriendRequestsProvider><ChatProvider><AppShell /></ChatProvider></FriendRequestsProvider></BalanceProvider>;
}

function AppShell() {
  const { t } = useTexts();
  const { user, logout } = useAuth();
  const location = useLocation();
  const navigate = useNavigate();
  const [menuOpen, setMenuOpen] = useState(false);
  const menuButton = useRef(null);
  const administration = user?.role === 'Administrateur' && location.pathname.startsWith('/admin');
  const navItems = administration ? ADMIN_NAV_ITEMS : NAV_ITEMS;
  const { balance, refresh } = useBalance();
  const friendRequests = useFriendRequests();
  const refreshFriendRequests = friendRequests.refresh;
  const { unread, refreshUnread } = useChat();
  const badges = {
    friends: { count: friendRequests.pending, label: 'Friends_PendingBadge' },
    messages: { count: unread.total, label: 'Messages_UnreadBadge' }
  };

  useEffect(() => { setMenuOpen(false); }, [location.pathname]);
  useEffect(() => { refresh(); }, [location.pathname, refresh]);
  useEffect(() => { if (!administration) refreshFriendRequests(); }, [location.pathname, administration, refreshFriendRequests]);
  useEffect(() => { if (!administration) refreshUnread(); }, [location.pathname, administration, refreshUnread]);

  function closeMenuWithEscape(event) {
    if (event.key !== 'Escape' || !menuOpen) return;
    setMenuOpen(false);
    menuButton.current?.focus();
  }
  return (
    <ThemedPage>
      <a className="skip-link" href="#contenu">
        {t('Nav_SkipToContent')}
      </a>
      <header className="hd-head user-header">
        <div className="hd-wrap hd-espace">
          <div className="hd-left">
            <NavLink className="hd-brand" to="/">
              <MoonIcon />
              SleepTrack
            </NavLink>
          </div>
          <div className="hd-right">
            {administration ? <span className="header-balance header-role"><Icon name="shield" /><span>{t('Common_Administration')}</span></span> : <Link className="header-balance" to="/credits" aria-label={t('Credits_Balance')}><Icon name="wallet" />{balance !== null ? t('Web_CreditCount', balance) : '—'}</Link>}
            <ThemeToggle />
            <AccountMenu />
          </div>
        </div>
      </header>
      <div className="user-shell">
        <aside className="user-sidebar" data-menu-open={menuOpen} onKeyDown={closeMenuWithEscape}>
          <button ref={menuButton} className="sidebar-menu-toggle" type="button"
            aria-expanded={menuOpen} aria-controls="user-navigation" aria-label={t('Layout_ToggleMenu')}
            onClick={() => setMenuOpen(!menuOpen)}>
            <Icon name={menuOpen ? 'close' : 'menu'} /><span>{t('Nav_Main')}</span>
            <Icon name="chevron" className="menu-chevron" />
          </button>
          <p className="eyebrow">{t(administration ? 'Common_Administration' : 'Common_YourSpace')}</p>
          <nav id="user-navigation" aria-label={t('Nav_Main')} onClick={() => setMenuOpen(false)}>{navItems.map(item => <NavLink key={item.to} to={item.to}><Icon name={item.icon} /><span>{t(item.label)}</span>{item.badge && badges[item.badge].count > 0 && <span className="nav-badge"><span aria-hidden="true">{badges[item.badge].count}</span><span className="ap-sr">{t(badges[item.badge].label, badges[item.badge].count)}</span></span>}</NavLink>)}
            <button className="sidebar-logout" type="button" onClick={() => { logout(); navigate('/'); }}><Icon name="logout" />{t('Nav_Logout')}</button>
            {user?.role === 'Administrateur' && !administration && <NavLink to="/admin/utilisateurs"><Icon name="shield" />{t('Common_Administration')}</NavLink>}
          </nav>
          <div className="sidebar-note"><Icon name="leaf" /><p>{t('Web_SidebarNote')}</p><small>{t('Home_Tagline')}</small></div>
        </aside>
        <main id="contenu" className={administration ? 'user-content admin-content' : 'user-content'} tabIndex={-1}><ErrorBoundary><Outlet /></ErrorBoundary></main>
      </div>
      <Footer />
      <HelpAssistant />
    </ThemedPage>
  );
}
