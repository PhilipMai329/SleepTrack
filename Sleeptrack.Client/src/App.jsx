// Routes de l'application.
import { lazy, Suspense, useEffect } from 'react';
import { Navigate, Route, Routes, useLocation } from 'react-router';
import { GuestOnly, RequireAuth } from './auth/AuthContext.jsx';
import RegisterPage from './pages/auth/RegisterPage.jsx';
import ForgotPasswordPage from './pages/auth/ForgotPasswordPage.jsx';
import ResetPasswordPage from './pages/auth/ResetPasswordPage.jsx';
import TwoFactorCodePage from './pages/auth/TwoFactorCodePage.jsx';
import { useTexts } from './i18n/TextsContext.jsx';
import { NotFoundPage, PrivacyPage, ServerErrorPage } from './pages/public/InfoPages.jsx';
import EnableTwoFactorPage from './pages/profile/EnableTwoFactorPage.jsx';
import RecoveryCodesPage from './pages/profile/RecoveryCodesPage.jsx';
import CompleteProfilePage from './pages/profile/CompleteProfilePage.jsx';
import AppLayout from './components/AppLayout.jsx';
import PublicPagesLayout from './components/PublicPagesLayout.jsx';
import ArticlesPage from './pages/articles/ArticlesPage.jsx';
import ArticlePage from './pages/articles/ArticlePage.jsx';
import EquipmentPage from './pages/equipment/EquipmentPage.jsx';
import LoginPage from './pages/LoginPage.jsx';
import ReportsPage from './pages/reports/ReportsPage.jsx';
import ReportDetailPage from './pages/reports/ReportDetailPage.jsx';
import CreditsPage from './pages/credits/CreditsPage.jsx';
import ProfilePage from './pages/profile/ProfilePage.jsx';
import NightsPage from './pages/nights/NightsPage.jsx';
import NightFormPage from './pages/nights/NightFormPage.jsx';
import HabitsPage from './pages/habits/HabitsPage.jsx';
import HabitFormPage from './pages/habits/HabitFormPage.jsx';
import AdminLayout from './pages/admin/AdminLayout.jsx';
import AdminUsersPage from './pages/admin/AdminUsersPage.jsx';
import AdminActivityPage from './pages/admin/AdminActivityPage.jsx';
import OrdersPage from './pages/orders/OrdersPage.jsx';
import FriendsPage from './pages/friends/FriendsPage.jsx';
import MessagesPage from './pages/messages/MessagesPage.jsx';
import AdminEquipmentPage from './pages/admin/equipment/AdminEquipmentPage.jsx';
import AdminEquipmentDetailPage from './pages/admin/equipment/AdminEquipmentDetailPage.jsx';
import AdminEquipmentFormPage from './pages/admin/equipment/AdminEquipmentFormPage.jsx';
import AdminEquipmentDeletePage from './pages/admin/equipment/AdminEquipmentDeletePage.jsx';
import AdminArticlesPage from './pages/admin/articles/AdminArticlesPage.jsx';
import AdminArticleDetailPage from './pages/admin/articles/AdminArticleDetailPage.jsx';
import AdminArticleFormPage from './pages/admin/articles/AdminArticleFormPage.jsx';
import AdminArticleDeletePage from './pages/admin/articles/AdminArticleDeletePage.jsx';

const HomePage = lazy(() => import('./pages/home/HomePage.jsx'));
const DashboardPage = lazy(() => import('./pages/dashboard/DashboardPage.jsx'));
const PAGE_TITLES = {
  admin: 'Common_Administration', connexion: 'Login_Title', inscription: 'Register_Title',
  'mot-de-passe-oublie': 'ForgotPassword_Title', 'reinitialiser-mot-de-passe': 'ResetPassword_Title',
  'tableau-de-bord': 'Nav_Dashboard', nuits: 'Nav_Nights', habitudes: 'Nav_Habits',
  rapports: 'Nav_Reports', credits: 'Nav_Credits', commandes: 'Web_Orders', amis: 'Nav_Friends', messages: 'Nav_Messages', profil: 'Nav_Profile',
  articles: 'Common_Articles', equipement: 'Common_Equipment', confidentialite: 'Footer_Privacy'
};

export default function App() {
  const { pathname } = useLocation();
  const { t } = useTexts();
  const titleKey = pathname === '/' ? 'Home_Title' : PAGE_TITLES[pathname.split('/')[1]];
  const title = titleKey ? t(titleKey) : 'SleepTrack';
  useEffect(() => { window.scrollTo(0, 0); }, [pathname]);
  useEffect(() => { document.title = `${title} — SleepTrack`; }, [title]);
  return (
    <Routes>
      <Route path="/" element={<Suspense fallback={<p role="status">{t('App_Loading')}</p>}><HomePage /></Suspense>} />
      <Route path="/connexion" element={<GuestOnly><LoginPage /></GuestOnly>} />
      <Route path="/connexion/code" element={<TwoFactorCodePage />} />
      <Route path="/inscription" element={<GuestOnly><RegisterPage /></GuestOnly>} />
      <Route path="/mot-de-passe-oublie" element={<GuestOnly><ForgotPasswordPage /></GuestOnly>} />
      <Route path="/reinitialiser-mot-de-passe" element={<ResetPasswordPage />} />
      <Route element={<PublicPagesLayout />}>
        <Route path="/articles" element={<ArticlesPage />} />
        <Route path="/articles/:slug" element={<ArticlePage />} />
        <Route path="/equipement" element={<EquipmentPage />} />
        <Route path="/equipment" element={<Navigate to="/equipement" replace />} />
        <Route path="/confidentialite" element={<PrivacyPage />} />
        <Route path="/erreur" element={<ServerErrorPage />} />
        <Route path="*" element={<NotFoundPage />} />
      </Route>
      <Route
        element={
          <RequireAuth>
            <AppLayout />
          </RequireAuth>
        }
      >
        <Route path="/tableau-de-bord" element={<Suspense fallback={<p role="status">{t('App_Loading')}</p>}><DashboardPage /></Suspense>} />
        <Route path="/nuits" element={<NightsPage />} />
        <Route path="/nuits/nouvelle" element={<NightFormPage />} />
        <Route path="/nuits/:id" element={<NightFormPage />} />
        <Route path="/habitudes" element={<HabitsPage />} />
        <Route path="/habitudes/nouvelle" element={<HabitFormPage />} />
        <Route path="/habitudes/:id" element={<HabitFormPage />} />
        <Route path="/rapports" element={<ReportsPage />} />
        <Route path="/rapports/:id" element={<ReportDetailPage />} />
        <Route path="/credits" element={<CreditsPage />} />
        <Route path="/commandes" element={<OrdersPage />} />
        <Route path="/commandes/:id" element={<OrdersPage />} />
        <Route path="/amis" element={<FriendsPage />} />
        <Route path="/messages" element={<MessagesPage />} />
        <Route path="/messages/:friendId" element={<MessagesPage />} />
        <Route path="/profil" element={<ProfilePage />} />
        <Route path="/profil/completer" element={<CompleteProfilePage />} />
        <Route path="/profil/double-authentification" element={<EnableTwoFactorPage />} />
        <Route path="/profil/codes-recuperation" element={<RecoveryCodesPage />} />
        <Route path="/admin" element={<AdminLayout />}>
          <Route index element={<Navigate to="/admin/utilisateurs" replace />} />
          <Route path="utilisateurs" element={<AdminUsersPage />} />
          <Route path="materiel" element={<AdminEquipmentPage />} />
          <Route path="materiel/nouveau" element={<AdminEquipmentFormPage />} />
          <Route path="materiel/:id" element={<AdminEquipmentDetailPage />} />
          <Route path="materiel/:id/modifier" element={<AdminEquipmentFormPage />} />
          <Route path="materiel/:id/supprimer" element={<AdminEquipmentDeletePage />} />
          <Route path="articles" element={<AdminArticlesPage />} />
          <Route path="articles/nouveau" element={<AdminArticleFormPage />} />
          <Route path="articles/:id" element={<AdminArticleDetailPage />} />
          <Route path="articles/:id/modifier" element={<AdminArticleFormPage />} />
          <Route path="articles/:id/supprimer" element={<AdminArticleDeletePage />} />
          <Route path="transactions" element={<AdminActivityPage key="transactions" />} />
          <Route path="rapports" element={<AdminActivityPage key="reports" reports />} />
        </Route>
        <Route path="/administration" element={<Navigate to="/admin/utilisateurs" replace />} />
      </Route>
    </Routes>
  );
}
