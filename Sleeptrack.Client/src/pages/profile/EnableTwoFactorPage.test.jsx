// Tests de l'activation de la double authentification.
import '@testing-library/jest-dom/vitest';
import { StrictMode } from 'react';
import { cleanup, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import EnableTwoFactorPage from './EnableTwoFactorPage.jsx';
import { apiFetch } from '../../api/client.js';

vi.mock('../../api/client.js', () => ({ apiFetch: vi.fn() }));
vi.mock('../../i18n/TextsContext.jsx', () => ({ useTexts: () => ({ language: 'fr', t: (key) => key }) }));
vi.mock('qrcode', () => ({ default: { toDataURL: vi.fn(async () => 'data:image/png;base64,AAAA') } }));

beforeEach(() => {
  apiFetch.mockReset();
  apiFetch.mockImplementation(async () => ({
    sharedKey: 'ABCD EFGH IJKL MNOP',
    authenticatorUri: 'otpauth://totp/SleepTrack:test?secret=ABCDEFGHIJKLMNOP'
  }));
});
afterEach(cleanup);

it('ne demande qu’une seule clé même quand StrictMode exécute l’effet deux fois', async () => {
  render(
    <StrictMode>
      <MemoryRouter>
        <EnableTwoFactorPage />
      </MemoryRouter>
    </StrictMode>
  );

  expect(await screen.findByText('ABCD EFGH IJKL MNOP')).toBeInTheDocument();
  expect(await screen.findByRole('img', { name: 'TwoFactor_Qr_Alt' })).toBeInTheDocument();
  const setupCalls = apiFetch.mock.calls.filter(([path]) => path === '/api/users/me/2fa/setup');
  expect(setupCalls).toHaveLength(1);
});
