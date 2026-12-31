// Tests du tableau de bord.
import { fireEvent, render, screen, waitFor, cleanup } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import DashboardPage from './DashboardPage.jsx';
import { apiFetch } from '../../api/client.js';

vi.mock('../../api/client.js', () => ({ apiFetch: vi.fn() }));
vi.mock('../../auth/AuthContext.jsx', () => ({ useAuth: () => ({ user: { email: 'demo@sleeptrack.test' } }) }));
vi.mock('../../i18n/TextsContext.jsx', () => ({ useTexts: () => ({ language: 'fr', t: (key, ...args) => [key, ...args].join('|') }) }));
vi.mock('./useScoreHub.js', () => ({ default: () => 'connected' }));
vi.mock('./Charts.jsx', () => ({ DurationChart: () => null, ScheduleChart: () => null, ScoreChart: () => null }));

const mascot = { id: 'forme', key: 'Forme', label: 'En forme', message: 'État reçu du serveur' };
const summary = { latestScore: null, mascot, latestHabitScore: null, latestHabitDate: null, targetSleepHours: 8, nightsInPeriod: 0 };

beforeEach(() => { apiFetch.mockReset(); });
afterEach(cleanup);

it('affiche la mascotte d’accueil et les actions quand le compte ne contient aucune nuit', async () => {
  apiFetch.mockImplementation(path => Promise.resolve(path.includes('/summary') ? { ...summary, mascot: { ...mascot, id: 'accueil', label: 'Bienvenue' } } : []));
  render(<MemoryRouter><DashboardPage /></MemoryRouter>);
  expect(await screen.findByText('Dashboard_NoScore_Title')).toBeInTheDocument();
  expect(screen.getByRole('img', { name: /Bienvenue/ })).toHaveAttribute('data-state', 'accueil');
  expect(screen.getByRole('link', { name: 'Dashboard_EnterNight' })).toHaveAttribute('href', expect.stringContaining('/nuits/nouvelle'));
});

it('charge le score et la mascotte de la nuit choisie depuis l’API', async () => {
  const latest = { date: '2026-11-29', totalScore: 82, durationScore: 35, qualityScore: 27, routineScore: 20, mascot };
  const selected = { ...latest, date: '2026-11-28', totalScore: 22, mascot: { ...mascot, id: 'epuisee', label: 'Épuisée' } };
  apiFetch.mockImplementation(path => Promise.resolve(
    path.includes('/summary') ? { ...summary, latestScore: latest, nightsInPeriod: 2 } :
    path.includes('/nights') ? [{ date: selected.date, totalScore: 22, sleepHours: 4 }, { date: latest.date, totalScore: 82, sleepHours: 8 }] :
    path === '/api/scores/2026-11-28' ? selected : []));
  render(<MemoryRouter><DashboardPage /></MemoryRouter>);
  expect(await screen.findByRole('img', { name: /En forme/ })).toHaveAttribute('data-state', 'forme');
  fireEvent.click(screen.getByRole('button', { name: /22 \/ 100/ }));
  await waitFor(() => expect(screen.getByRole('img', { name: /Épuisée/ })).toHaveAttribute('data-state', 'epuisee'));
  expect(apiFetch).toHaveBeenCalledWith('/api/scores/2026-11-28', expect.objectContaining({ signal: expect.any(AbortSignal) }));
});
