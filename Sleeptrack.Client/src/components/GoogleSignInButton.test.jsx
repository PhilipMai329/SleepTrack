// Tests du bouton Google.
import '@testing-library/jest-dom/vitest';
import { act, cleanup, render, screen, waitFor } from '@testing-library/react';
import { MemoryRouter, Route, Routes, useLocation } from 'react-router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import GoogleSignInButton from './GoogleSignInButton.jsx';
import { apiFetch } from '../api/client.js';
import { loadGoogleIdentity } from '../lib/googleIdentity.js';

const loginWithGoogle = vi.fn();
const google = { accounts: { id: { initialize: vi.fn(), renderButton: vi.fn() } } };

vi.mock('../api/client.js', () => ({ apiFetch: vi.fn() }));
vi.mock('../lib/googleIdentity.js', () => ({ loadGoogleIdentity: vi.fn() }));
vi.mock('../auth/AuthContext.jsx', () => ({ useAuth: () => ({ loginWithGoogle }) }));
vi.mock('../i18n/TextsContext.jsx', () => ({ useTexts: () => ({ t: (key) => key, language: 'fr' }) }));

function Where() {
  const location = useLocation();
  return <p data-testid="where">{location.pathname}|{location.state?.email ?? ''}</p>;
}

function renderButton() {
  render(
    <MemoryRouter initialEntries={['/connexion']}>
      <Routes>
        <Route path="/connexion" element={<GoogleSignInButton text="signin_with" />} />
        <Route path="*" element={<Where />} />
      </Routes>
    </MemoryRouter>
  );
}

async function signInWithGoogle() {
  await waitFor(() => expect(google.accounts.id.initialize).toHaveBeenCalled());
  const { callback } = google.accounts.id.initialize.mock.calls.at(-1)[0];
  await callback({ credential: 'jeton-google' });
}

beforeEach(() => {
  apiFetch.mockReset();
  loginWithGoogle.mockReset();
  google.accounts.id.initialize.mockReset();
  google.accounts.id.renderButton.mockReset();
  loadGoogleIdentity.mockResolvedValue(google);
});
afterEach(() => {
  cleanup();
  delete document.documentElement.dataset.theme;
  localStorage.clear();
});

it('n’affiche rien si Google n’est pas configuré sur le serveur', async () => {
  apiFetch.mockResolvedValue({ enabled: false, clientId: null });
  renderButton();
  await waitFor(() => expect(apiFetch).toHaveBeenCalledWith('/api/auth/google/config'));
  expect(screen.queryByTestId('google-signin-button')).not.toBeInTheDocument();
  expect(loadGoogleIdentity).not.toHaveBeenCalled();
});

it('affiche le bouton de Google et connecte avec le jeton reçu', async () => {
  apiFetch.mockResolvedValue({ enabled: true, clientId: 'client.apps.googleusercontent.com' });
  loginWithGoogle.mockResolvedValue({ token: 'jwt', user: { email: 'a@b.c' } });
  renderButton();

  expect(await screen.findByTestId('google-signin-button')).toBeInTheDocument();
  await signInWithGoogle();

  expect(google.accounts.id.initialize.mock.calls[0][0].client_id).toBe('client.apps.googleusercontent.com');
  expect(google.accounts.id.renderButton).toHaveBeenCalled();
  expect(loginWithGoogle).toHaveBeenCalledWith('jeton-google', false);
  expect(await screen.findByTestId('where')).toHaveTextContent('/tableau-de-bord|');
});

it('envoie vers la page du code quand la double authentification est activée', async () => {
  apiFetch.mockResolvedValue({ enabled: true, clientId: 'client' });
  loginWithGoogle.mockResolvedValue({ twoFactorRequired: true, twoFactorToken: 'defi', user: { email: 'a@b.c' } });
  renderButton();

  await signInWithGoogle();

  expect(await screen.findByTestId('where')).toHaveTextContent('/connexion/code|a@b.c');
});

it('affiche le message de l’API si la connexion est refusée', async () => {
  apiFetch.mockResolvedValue({ enabled: true, clientId: 'client' });
  loginWithGoogle.mockRejectedValue(Object.assign(new Error('401'), { status: 401, title: 'Connexion Google refusée.' }));
  renderButton();

  await signInWithGoogle();

  expect(await screen.findByRole('alert')).toHaveTextContent('Connexion Google refusée.');
});

it('redessine le bouton en sombre quand le thème du site change', async () => {
  apiFetch.mockResolvedValue({ enabled: true, clientId: 'client' });
  localStorage.setItem('sleeptrack.theme', 'light');
  renderButton();
  await waitFor(() => expect(google.accounts.id.renderButton).toHaveBeenCalled());
  expect(google.accounts.id.renderButton.mock.calls.at(-1)[1].theme).toBe('outline');

  await act(async () => {
    localStorage.setItem('sleeptrack.theme', 'dark');
    document.documentElement.dataset.theme = 'dark';
  });

  await waitFor(() => expect(google.accounts.id.renderButton.mock.calls.at(-1)[1].theme).toBe('filled_black'));
});
