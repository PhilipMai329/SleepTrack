// Mise en page des pages publiques.
import { Outlet } from 'react-router';
import { useAuth } from '../auth/AuthContext.jsx';
import { useTexts } from '../i18n/TextsContext.jsx';
import AppLayout, { Footer, PublicHeader } from './AppLayout.jsx';
import ErrorBoundary from './ErrorBoundary.jsx';
import HelpAssistant from './HelpAssistant.jsx';
import ThemedPage from './ThemedPage.jsx';

export default function PublicPagesLayout() {
  const { t } = useTexts();
  const { user, loading } = useAuth();
  if (loading) return null;
  if (user) return <AppLayout />;
  return (
    <ThemedPage>
      <a className="skip-link" href="#contenu">
        {t('Nav_SkipToContent')}
      </a>
      <PublicHeader showAccount />
      <main id="contenu" tabIndex={-1}>
        <ErrorBoundary>
          <Outlet />
        </ErrorBoundary>
      </main>
      <Footer />
      <HelpAssistant />
    </ThemedPage>
  );
}
