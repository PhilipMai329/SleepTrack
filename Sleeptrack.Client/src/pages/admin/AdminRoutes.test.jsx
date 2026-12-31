// Tests des routes de l'administration.
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, expect, it, vi } from 'vitest';
import App from '../../App.jsx';

const { apiFetch } = vi.hoisted(() => ({ apiFetch: vi.fn() }));
vi.mock('../../api/client.js', () => ({ apiFetch, LANGUAGES: [] }));
vi.mock('../../auth/AuthContext.jsx', () => ({
  useAuth: () => ({ user: { role: 'Administrateur', email: 'admin@sleeptrack.test' }, logout: vi.fn() }),
  RequireAuth: ({ children }) => children,
  GuestOnly: ({ children }) => children
}));
vi.mock('../../i18n/TextsContext.jsx', () => ({ useTexts: () => ({ t: key => key, language: 'fr' }) }));
vi.mock('../../components/galaxy/GalaxyBackground.jsx', () => ({ default: () => null }));
vi.mock('../../components/ThemeToggle.jsx', () => ({ default: () => null }));
afterEach(() => { cleanup(); vi.restoreAllMocks(); });

it('passe des transactions aux rapports sans réutiliser les données de la rubrique précédente', async () => {
  vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
  apiFetch.mockImplementation(async path => {
    const page = (items) => ({ items, page: 1, pageSize: 20, totalCount: items.length });
    if (path.startsWith('/api/credits')) return { balance: 10 };
    if (path.startsWith('/api/admin/transactions?')) return page([{ id: 't1', userEmail: 'transaction@sleeptrack.test', createdAt: '2026-12-01T12:00:00Z', typeLabel: 'Don', amount: 10, balance: 10 }]);
    if (path.startsWith('/api/admin/reports?')) return page([{ id: 'r1', userEmail: 'rapport@sleeptrack.test', createdAt: '2026-12-01T12:00:00Z', dateRangeStart: '2026-11-01', dateRangeEnd: '2026-11-30', hasPdf: true }]);
    return [];
  });
  render(<MemoryRouter initialEntries={['/admin/transactions']}><App /></MemoryRouter>);
  expect(await screen.findByText('transaction@sleeptrack.test')).toBeInTheDocument();
  fireEvent.click(screen.getByRole('link', { name: 'AdminUsers_Reports_Title' }));
  expect(await screen.findByText('rapport@sleeptrack.test')).toBeInTheDocument();
  expect(screen.queryByText('transaction@sleeptrack.test')).not.toBeInTheDocument();
  expect(screen.getByText('AdminUsers_Pdf_Yes')).toBeInTheDocument();
});

it('limite les transactions à un compte choisi dans Admin : Utilisateurs, avec un filtre par type', async () => {
  vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
  const userId = 'aaaaaaaaaaaaaaaaaaaaaaaa';
  apiFetch.mockImplementation(async path => path.startsWith('/api/admin/transactions?')
    ? { items: [{ id: 't1', userEmail: 'compte@sleeptrack.test', createdAt: '2026-12-01T12:00:00Z', typeLabel: 'Dépense', amount: -1, balance: 9 }], page: 1, pageSize: 20, totalCount: 1 }
    : path.startsWith('/api/credits') ? { balance: 10 } : []);
  render(<MemoryRouter initialEntries={[`/admin/transactions?utilisateur=${userId}&type=Spend`]}><App /></MemoryRouter>);
  expect(await screen.findByText(/^Filters_Account/)).toBeInTheDocument();
  expect(apiFetch).toHaveBeenCalledWith(`/api/admin/transactions?page=1&pageSize=20&type=Spend&userId=${userId}`);
  expect(screen.getByLabelText('Credits_Col_Type')).toHaveValue('Spend');
});
