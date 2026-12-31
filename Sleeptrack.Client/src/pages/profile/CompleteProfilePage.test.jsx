// Tests de la page Compléter mon profil.
import '@testing-library/jest-dom/vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import CompleteProfilePage from './CompleteProfilePage.jsx';
import { apiFetch } from '../../api/client.js';

const setUser = vi.fn();
vi.mock('../../api/client.js', () => ({ apiFetch: vi.fn() }));
vi.mock('../../auth/AuthContext.jsx', () => ({ useAuth: () => ({ setUser }) }));
vi.mock('../../i18n/TextsContext.jsx', () => ({ useTexts: () => ({ t: (key) => key, language: 'fr' }) }));

beforeEach(() => {
  apiFetch.mockReset();
  setUser.mockReset();
});
afterEach(cleanup);

function renderPage() {
  render(
    <MemoryRouter initialEntries={['/profil/completer']}>
      <Routes>
        <Route path="/profil/completer" element={<CompleteProfilePage />} />
        <Route path="/tableau-de-bord" element={<p>Tableau de bord</p>} />
      </Routes>
    </MemoryRouter>
  );
}

it('demande la date de naissance et le consentement avant d’envoyer', () => {
  renderPage();
  fireEvent.click(screen.getByRole('button', { name: 'CompleteProfile_Submit' }));

  expect(screen.getByText('Account_DateOfBirth_Required')).toBeInTheDocument();
  expect(screen.getByText('Register_Consent_Required')).toBeInTheDocument();
  expect(apiFetch).not.toHaveBeenCalled();
});

it('enregistre le profil, met à jour l’utilisateur et ouvre le tableau de bord', async () => {
  apiFetch.mockResolvedValue({ id: 'u1', email: 'a@b.c', profileIncomplete: false });
  renderPage();

  fireEvent.change(screen.getByLabelText('Account_DateOfBirth'), { target: { value: '1999-03-04' } });
  fireEvent.click(screen.getByLabelText('Register_Consent'));
  fireEvent.click(screen.getByRole('button', { name: 'CompleteProfile_Submit' }));

  await waitFor(() => expect(setUser).toHaveBeenCalledWith({ id: 'u1', email: 'a@b.c', profileIncomplete: false }));
  expect(apiFetch).toHaveBeenCalledWith('/api/users/me/complete-profile', expect.objectContaining({
    method: 'POST',
    body: expect.objectContaining({ dateOfBirth: '1999-03-04', targetSleepHours: 8, consent: true })
  }));
  expect(await screen.findByText('Tableau de bord')).toBeInTheDocument();
});
