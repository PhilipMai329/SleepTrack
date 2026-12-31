// Tests de la mise en page de l'espace connecté.
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import AppLayout from './AppLayout.jsx';
import AdminLayout from '../pages/admin/AdminLayout.jsx';

const { session } = vi.hoisted(() => ({ session: { user: null, logout: vi.fn(), pending: 0, unread: 0 } }));

vi.mock('../api/client.js', () => ({
  apiFetch: vi.fn(async (path) => (path.startsWith('/api/friends/requests') ? { items: [], totalCount: session.pending }
    : path === '/api/messages/unread-count' ? { total: session.unread, byFriend: {} } : { balance: 10 })),
  LANGUAGES: []
}));
vi.mock('../auth/AuthContext.jsx', () => ({ useAuth: () => session }));
vi.mock('../i18n/TextsContext.jsx', () => ({ useTexts: () => ({ t: key => key, language: 'fr', setLanguage: vi.fn() }) }));
vi.mock('./ThemeToggle.jsx', () => ({ default: () => null }));
vi.mock('../lib/useChatHub.js', () => ({ default: () => 'connected' }));
vi.mock('./galaxy/GalaxyBackground.jsx', () => ({ default: () => null }));

afterEach(cleanup);
beforeEach(() => {
  session.user = { id: 'test', email: 'test@sleeptrack.test', role: 'Utilisateur' };
  session.pending = 0;
  session.unread = 0;
});

function openPage(path = '/nuits') {
  render(<MemoryRouter initialEntries={[path]}><Routes><Route element={<AppLayout />}>
    <Route path="/nuits" element={<h1>Nuits</h1>} />
    <Route path="/habitudes" element={<h1>Habitudes</h1>} />
    <Route path="/admin" element={<AdminLayout />}>
      <Route path="utilisateurs" element={<h1>Comptes</h1>} />
      <Route path="articles" element={<h1>Articles</h1>} />
    </Route>
  </Route><Route path="/acces-refuse" element={<h1>Accès refusé</h1>} /></Routes></MemoryRouter>);
}

it('ouvre et ferme le menu, puis le referme quand une page est choisie', async () => {
  openPage();
  const button = screen.getByRole('button', { name: 'Layout_ToggleMenu' });
  expect(button).toHaveAttribute('aria-expanded', 'false');
  expect(document.getElementById(button.getAttribute('aria-controls'))).toBeInTheDocument();
  fireEvent.click(button);
  expect(button).toHaveAttribute('aria-expanded', 'true');
  fireEvent.click(button);
  expect(button).toHaveAttribute('aria-expanded', 'false');
  fireEvent.click(button);
  fireEvent.click(screen.getByRole('link', { name: 'Nav_Habits' }));
  expect(await screen.findByRole('heading', { name: 'Habitudes' })).toBeInTheDocument();
  expect(button).toHaveAttribute('aria-expanded', 'false');
});

it('permet de fermer le menu avec Échap et remet le focus sur son bouton', () => {
  openPage();
  const button = screen.getByRole('button', { name: 'Layout_ToggleMenu' });
  fireEvent.click(button);
  const link = within(screen.getByRole('navigation', { name: 'Nav_Main' })).getByRole('link', { name: 'Nav_Profile' });
  link.focus();
  fireEvent.keyDown(link, { key: 'Escape' });
  expect(button).toHaveAttribute('aria-expanded', 'false');
  expect(button).toHaveFocus();
});

it('affiche les rubriques admin et marque seulement la rubrique ouverte comme active', () => {
  session.user = { ...session.user, role: 'Administrateur' };
  openPage('/admin/articles');
  const nav = within(screen.getByRole('navigation', { name: 'Nav_Main' }));
  expect(nav.getByRole('link', { name: 'Common_Articles' })).toHaveAttribute('aria-current', 'page');
  expect(nav.getByRole('link', { name: 'AdminUsers_Users_Title' })).not.toHaveAttribute('aria-current');
  expect(nav.getByRole('link', { name: 'Common_Equipment' })).toBeInTheDocument();
  expect(nav.getByRole('link', { name: 'AdminUsers_Transactions_Title' })).toBeInTheDocument();
  expect(nav.getByRole('link', { name: 'AdminUsers_Reports_Title' })).toBeInTheDocument();
  expect(nav.queryByRole('link', { name: 'Nav_Nights' })).not.toBeInTheDocument();
});

it('refuse les pages admin à un utilisateur ordinaire', async () => {
  openPage('/admin/utilisateurs');
  expect(await screen.findByRole('heading', { name: 'AccessDenied_Title' })).toBeInTheDocument();
  expect(screen.queryByRole('heading', { name: 'Comptes' })).not.toBeInTheDocument();
});

it('affiche le lien Amis avec le nombre de demandes reçues, et rien quand il n’y en a pas', async () => {
  session.pending = 3;
  openPage();
  const nav = within(screen.getByRole('navigation', { name: 'Nav_Main' }));
  const link = await nav.findByRole('link', { name: /^Nav_Friends/ });
  expect(link).toHaveAttribute('href', '/amis');
  expect(within(link).getByText('3')).toBeInTheDocument();
  cleanup();

  session.pending = 0;
  openPage();
  const empty = within(screen.getByRole('navigation', { name: 'Nav_Main' })).getByRole('link', { name: 'Nav_Friends' });
  expect(empty.querySelector('.nav-badge')).toBeNull();
});

it('affiche le lien Messages avec le nombre de messages non lus', async () => {
  session.unread = 4;
  openPage();
  const nav = within(screen.getByRole('navigation', { name: 'Nav_Main' }));
  const link = await nav.findByRole('link', { name: /^Nav_Messages/ });
  expect(link).toHaveAttribute('href', '/messages');
  expect(await within(link).findByText('4')).toBeInTheDocument();
});
