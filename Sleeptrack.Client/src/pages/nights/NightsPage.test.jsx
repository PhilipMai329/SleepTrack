// Tests de la liste des nuits.
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, useLocation } from 'react-router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import NightsPage from './NightsPage.jsx';
import { apiFetch } from '../../api/client.js';

vi.mock('../../api/client.js', () => ({ apiFetch: vi.fn() }));
vi.mock('../../i18n/TextsContext.jsx', () => ({
  useTexts: () => ({ language: 'fr', t: (key, ...args) => [key, ...args].join('|') })
}));

const night = {
  id: 'night-1', date: '2026-11-29', bedTime: '2026-11-28T22:00:00', wakeTime: '2026-11-29T06:00:00',
  sleepOnsetMinutes: 10, awakenings: 1, qualityRating: 8, refreshmentRating: 7
};
let entries;

beforeEach(() => {
  entries = [night];
  apiFetch.mockReset();
  apiFetch.mockImplementation(async (path, options) => {
    if (options?.method === 'DELETE') { entries = []; return null; }
    if (path.startsWith('/api/sleep-entries?')) return { items: entries, page: 1, pageSize: 20, totalCount: entries.length };
    return [];
  });
  Object.defineProperty(HTMLDialogElement.prototype, 'showModal', { configurable: true, value() { this.setAttribute('open', ''); } });
  Object.defineProperty(HTMLDialogElement.prototype, 'close', { configurable: true, value() { this.removeAttribute('open'); } });
});
afterEach(() => {
  cleanup();
  delete HTMLDialogElement.prototype.showModal;
  delete HTMLDialogElement.prototype.close;
  vi.restoreAllMocks();
});

async function openConfirmation() {
  render(<MemoryRouter><NightsPage /></MemoryRouter>);
  fireEvent.click(await screen.findByRole('button', { name: /^Common_Delete/ }));
  return screen.getByRole('dialog');
}

it('place Supprimer avec Modifier et permet d’annuler sans appeler la suppression', async () => {
  const dialog = await openConfirmation();
  const edit = screen.getByRole('link', { name: /^Entry_Edit/ });
  expect(within(edit.parentElement).getByRole('button', { name: /^Common_Delete/ })).toBeInTheDocument();
  expect(apiFetch.mock.calls.some(([, options]) => options?.method === 'DELETE')).toBe(false);
  fireEvent.click(within(dialog).getByRole('button', { name: 'Common_Cancel' }));
  expect(dialog).not.toHaveAttribute('open');
  expect(apiFetch.mock.calls.some(([, options]) => options?.method === 'DELETE')).toBe(false);
});

it('supprime uniquement la nuit confirmée puis recharge la liste et les scores', async () => {
  const dialog = await openConfirmation();
  fireEvent.click(within(dialog).getByRole('button', { name: 'Web_Confirm' }));
  await screen.findByText('Nights_Empty');
  expect(apiFetch).toHaveBeenCalledWith('/api/sleep-entries/night-1', { method: 'DELETE' });
  expect(apiFetch.mock.calls.filter(([path]) => path.startsWith('/api/sleep-entries?'))).toHaveLength(2);
  expect(apiFetch).toHaveBeenCalledWith('/api/scores?from=2026-11-29&to=2026-11-29');
  expect(screen.getByText(/^Nights_Deleted/)).toBeInTheDocument();
});

it('conserve la nuit et affiche l’erreur si le serveur refuse la suppression', async () => {
  const dialog = await openConfirmation();
  apiFetch.mockRejectedValueOnce({ title: 'Suppression refusée' });
  fireEvent.click(within(dialog).getByRole('button', { name: 'Web_Confirm' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('Suppression refusée');
  expect(screen.getByRole('link', { name: /^Entry_Edit/ })).toBeInTheDocument();
  await waitFor(() => expect(within(dialog).getByRole('button', { name: 'Web_Confirm' })).toBeEnabled());
});

function Location() {
  const location = useLocation();
  return <output data-testid="location">{location.pathname + location.search}</output>;
}

it('lit la page et les filtres dans l’adresse : recharger la page garde la même liste', async () => {
  render(<MemoryRouter initialEntries={['/nuits?du=2026-11-01&au=2026-11-30&page=2']}><NightsPage /><Location /></MemoryRouter>);
  await screen.findByRole('link', { name: /^Entry_Edit/ });
  expect(apiFetch).toHaveBeenCalledWith('/api/sleep-entries?page=2&pageSize=20&from=2026-11-01&to=2026-11-30');
  expect(screen.getByLabelText('Filters_From')).toHaveValue('2026-11-01');
  expect(screen.getByLabelText('Filters_To')).toHaveValue('2026-11-30');
});

it('revient à la page 1 quand un filtre change', async () => {
  render(<MemoryRouter initialEntries={['/nuits?page=3']}><NightsPage /><Location /></MemoryRouter>);
  fireEvent.change(await screen.findByLabelText('Filters_From'), { target: { value: '2026-11-15' } });
  fireEvent.click(screen.getByRole('button', { name: 'Filters_Apply' }));
  await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/nuits?du=2026-11-15'));
  expect(apiFetch).toHaveBeenCalledWith('/api/sleep-entries?page=1&pageSize=20&from=2026-11-15');
});

it('change de page avec la pagination et garde les filtres', async () => {
  vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
  apiFetch.mockImplementation(async (path) =>
    path.startsWith('/api/sleep-entries?') ? { items: entries, page: 1, pageSize: 20, totalCount: 45 } : []);
  render(<MemoryRouter initialEntries={['/nuits?du=2026-11-01']}><NightsPage /><Location /></MemoryRouter>);
  fireEvent.click(await screen.findByRole('button', { name: /Pagination_Next/ }));
  await waitFor(() => expect(screen.getByTestId('location')).toHaveTextContent('/nuits?du=2026-11-01&page=2'));
  expect(apiFetch).toHaveBeenCalledWith('/api/sleep-entries?page=2&pageSize=20&from=2026-11-01');
});

it('n’affiche jamais plus d’une page : 20 nuits au plus, puis la pagination', async () => {
  const many = Array.from({ length: 20 }, (_, index) => ({ ...night, id: `n-${index}`, date: `2026-10-${String(index + 1).padStart(2, '0')}` }));
  apiFetch.mockImplementation(async (path) =>
    path.startsWith('/api/sleep-entries?') ? { items: many, page: 1, pageSize: 20, totalCount: 137 } : []);
  render(<MemoryRouter><NightsPage /></MemoryRouter>);
  expect(await screen.findAllByRole('link', { name: /^Entry_Edit/ })).toHaveLength(20);
  expect(screen.getByRole('navigation', { name: 'Pagination_Label' })).toHaveTextContent('Pagination_Range|1|20|137');
});
