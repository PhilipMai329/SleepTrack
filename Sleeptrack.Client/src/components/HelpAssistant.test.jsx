// Tests de l'assistant d'aide.
import '@testing-library/jest-dom/vitest';
import { cleanup, fireEvent, render, screen, waitFor } from '@testing-library/react';
import { afterAll, afterEach, beforeAll, beforeEach, describe, expect, it, vi } from 'vitest';
import { apiFetch } from '../api/client.js';
import HelpAssistant from './HelpAssistant.jsx';

vi.mock('../api/client.js', () => ({ apiFetch: vi.fn() }));
vi.mock('../i18n/TextsContext.jsx', () => ({ useTexts: () => ({ t: (key) => key, language: 'fr' }) }));

beforeAll(() => {
  HTMLDialogElement.prototype.showModal = function () { this.open = true; };
  HTMLDialogElement.prototype.close = function () {
    this.open = false;
    this.dispatchEvent(new Event('close'));
  };
});
afterAll(() => {
  delete HTMLDialogElement.prototype.showModal;
  delete HTMLDialogElement.prototype.close;
});
beforeEach(() => {
  apiFetch.mockReset();
  apiFetch.mockImplementation(async (path, options) =>
    options?.method === 'POST'
      ? { answer: 'Le score est calculé sur 100 points.', status: 'Answered', sources: ['Score de sommeil'] }
      : { maximumLength: 600, questionsPerHour: 10 });
});
afterEach(cleanup);

function openAssistant() {
  fireEvent.click(screen.getByRole('button', { name: /Assistant_Open/ }));
}

function ask(text) {
  fireEvent.change(screen.getByLabelText('Assistant_Question'), { target: { value: text } });
  fireEvent.click(screen.getByRole('button', { name: 'Assistant_Send' }));
}

describe('HelpAssistant', () => {
  it('ouvre la fenêtre avec les textes traduits et charge les limites', async () => {
    render(<HelpAssistant />);
    openAssistant();
    expect(document.querySelector('dialog').open).toBe(true);
    expect(screen.getByText('Assistant_Disclaimer')).toBeInTheDocument();
    expect(screen.getByText('Assistant_Privacy')).toBeInTheDocument();
    await waitFor(() => expect(apiFetch).toHaveBeenCalledWith('/api/assistant'));
  });

  it("envoie la question avec apiFetch et affiche la réponse et ses sources", async () => {
    render(<HelpAssistant />);
    openAssistant();
    ask('Comment fonctionne le score ?');
    expect(await screen.findByText('Le score est calculé sur 100 points.')).toBeInTheDocument();
    expect(screen.getByText('Comment fonctionne le score ?')).toBeInTheDocument();
    expect(screen.getByText(/Score de sommeil/)).toBeInTheDocument();
    expect(apiFetch).toHaveBeenCalledWith('/api/assistant', expect.objectContaining({
      method: 'POST', body: { question: 'Comment fonctionne le score ?' }
    }));
  });

  it("n'envoie pas une question de moins de 3 caractères", () => {
    render(<HelpAssistant />);
    openAssistant();
    fireEvent.change(screen.getByLabelText('Assistant_Question'), { target: { value: ' ? ' } });
    expect(screen.getByRole('button', { name: 'Assistant_Send' })).toBeDisabled();
    expect(apiFetch).not.toHaveBeenCalledWith('/api/assistant', expect.objectContaining({ method: 'POST' }));
  });

  it("affiche le message traduit de l'API quand la limite est atteinte (429)", async () => {
    apiFetch.mockImplementation(async (path, options) => {
      if (options?.method === 'POST') throw Object.assign(new Error('429'), { status: 429, title: 'Limite atteinte. Réessayez dans 12 minute(s).' });
      return { maximumLength: 600, questionsPerHour: 10 };
    });
    render(<HelpAssistant />);
    openAssistant();
    ask('Comment fonctionne le score ?');
    expect(await screen.findByText('Limite atteinte. Réessayez dans 12 minute(s).')).toBeInTheDocument();
  });

  it("affiche « indisponible » quand le serveur ne répond pas", async () => {
    apiFetch.mockImplementation(async (path, options) => {
      if (options?.method === 'POST') throw Object.assign(new Error('0'), { status: 0, title: null });
      return { maximumLength: 600, questionsPerHour: 10 };
    });
    render(<HelpAssistant />);
    openAssistant();
    ask('Comment fonctionne le score ?');
    expect(await screen.findByText('Assistant_Unavailable')).toBeInTheDocument();
  });

  it('se ferme avec le bouton Fermer et rend le focus au bouton d’ouverture', () => {
    render(<HelpAssistant />);
    const launcher = screen.getByRole('button', { name: /Assistant_Open/ });
    fireEvent.click(launcher);
    fireEvent.click(screen.getByRole('button', { name: 'Assistant_Close', hidden: true }));
    expect(document.querySelector('dialog').open).toBe(false);
    expect(launcher).toHaveFocus();
  });
});
