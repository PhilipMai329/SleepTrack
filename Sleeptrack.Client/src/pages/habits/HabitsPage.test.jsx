// Tests de la liste des habitudes.
import { cleanup, fireEvent, render, screen, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import HabitsPage from './HabitsPage.jsx';
import { apiFetch } from '../../api/client.js';

vi.mock('../../api/client.js', () => ({ apiFetch: vi.fn() }));
vi.mock('../../i18n/TextsContext.jsx', () => ({
  useTexts: () => ({ language: 'fr', t: (key, ...args) => [key, ...args].join('|') })
}));

const habit = {
  id: 'habit-1', date: '2026-11-29', habitScore: 80, caffeineLastTime: 6, alcoholDrinks: 0,
  screenMinutesBeforeBed: 15, exerciseMinutes: 30, stressLevel: 3, napMinutes: 0
};
let entries;

beforeEach(() => {
  entries = [habit];
  apiFetch.mockReset();
  apiFetch.mockImplementation(async (path, options) => {
    if (options?.method === 'DELETE') { entries = []; return null; }
    return { items: entries, page: 1, pageSize: 20, totalCount: entries.length };
  });
  Object.defineProperty(HTMLDialogElement.prototype, 'showModal', { configurable: true, value() { this.setAttribute('open', ''); } });
  Object.defineProperty(HTMLDialogElement.prototype, 'close', { configurable: true, value() { this.removeAttribute('open'); } });
});
afterEach(() => {
  cleanup();
  delete HTMLDialogElement.prototype.showModal;
  delete HTMLDialogElement.prototype.close;
});

async function openConfirmation() {
  render(<MemoryRouter><HabitsPage /></MemoryRouter>);
  fireEvent.click(await screen.findByRole('button', { name: /^Common_Delete/ }));
  return screen.getByRole('dialog');
}

it('garde Modifier et Supprimer ensemble et permet d’annuler sans effacer la journée', async () => {
  const dialog = await openConfirmation();
  const edit = screen.getByRole('link', { name: /^Entry_Edit/ });
  expect(edit.parentElement).toHaveClass('entry-row-actions');
  expect(within(edit.parentElement).getByRole('button', { name: /^Common_Delete/ })).toBeInTheDocument();
  fireEvent.click(within(dialog).getByRole('button', { name: 'Common_Cancel' }));
  expect(apiFetch.mock.calls.some(([, options]) => options?.method === 'DELETE')).toBe(false);
  expect(dialog).not.toHaveAttribute('open');
});

it('supprime la journée confirmée puis actualise son historique', async () => {
  const dialog = await openConfirmation();
  fireEvent.click(within(dialog).getByRole('button', { name: 'Web_Confirm' }));
  await screen.findByText('Habits_Empty');
  expect(apiFetch).toHaveBeenCalledWith('/api/habit-entries/habit-1', { method: 'DELETE' });
  expect(screen.getByText(/^Habits_Deleted/)).toBeInTheDocument();
});

it('laisse la journée visible et affiche l’erreur si la suppression échoue', async () => {
  const dialog = await openConfirmation();
  apiFetch.mockRejectedValueOnce({ title: 'Suppression refusée' });
  fireEvent.click(within(dialog).getByRole('button', { name: 'Web_Confirm' }));
  expect(await screen.findByRole('alert')).toHaveTextContent('Suppression refusée');
  expect(screen.getByRole('link', { name: /^Entry_Edit/ })).toBeInTheDocument();
});
