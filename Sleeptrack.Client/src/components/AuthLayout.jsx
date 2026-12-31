// Mise en page des pages de connexion.
import { useTexts } from '../i18n/TextsContext.jsx';
import { Footer, PublicHeader } from './AppLayout.jsx';
import ThemedPage from './ThemedPage.jsx';

export default function AuthLayout({ children, welcomeCredits = false }) {
  const { t } = useTexts();
  return <ThemedPage><a className="skip-link" href="#contenu">{t('Nav_SkipToContent')}</a><PublicHeader />
    <main id="contenu" className="auth-editorial" tabIndex={-1}>
      <aside className="auth-story" aria-label={t('Web_AuthStory')}><p className="eyebrow">SleepTrack</p><h2>{t('Web_AuthStory')}</h2><div className="auth-moon" aria-hidden="true" />{welcomeCredits && <p className="auth-welcome"><strong>10</strong><span>{t('Web_WelcomeCredits')}</span></p>}<p>{t('Home_Tagline')}</p></aside>
      <div className="auth-editorial-form">{children}</div>
    </main><Footer /></ThemedPage>;
}
