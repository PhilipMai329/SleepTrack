// Tests de la page Messages.
import { act, cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter, Route, Routes } from 'react-router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import MessagesPage, { mergeMessages } from './MessagesPage.jsx';
import { apiFetch } from '../../api/client.js';

const { chat } = vi.hoisted(() => ({
  chat: { listeners: new Set(), unread: { total: 0, byFriend: {} }, status: 'connected', refreshUnread: () => {}, setOpenConversation: () => {} }
}));

vi.mock('../../api/client.js', () => {
  class ApiError extends Error {
    constructor(status, title, body) { super(title); this.status = status; this.title = title; this.body = body; }
  }
  return { apiFetch: vi.fn(), ApiError };
});
vi.mock('../../i18n/TextsContext.jsx', () => ({
  useTexts: () => ({ language: 'fr', t: (key, ...args) => [key, ...args].join('|') })
}));
vi.mock('../../components/ChatContext.jsx', () => ({
  useChat: () => ({
    ...chat,
    subscribe: (listener) => { chat.listeners.add(listener); return () => chat.listeners.delete(listener); }
  })
}));

const friends = [
  { id: 'f1', userId: 'marie', email: 'marie@test.ca', since: '2026-11-20T12:00:00Z' },
  { id: 'f2', userId: 'julie', email: 'julie@test.ca', since: '2026-11-21T12:00:00Z' }
];
const msg = (id, senderId, recipientId, text, minute) =>
  ({ id, senderId, recipientId, text, sentAt: `2026-12-07T10:${String(minute).padStart(2, '0')}:00Z`, read: true });
let history;
let totalCount;

beforeEach(() => {
  chat.listeners.clear();
  chat.unread = { total: 0, byFriend: {} };
  chat.refreshUnread = vi.fn();
  history = [msg('m2', 'marie', 'moi', 'Salut !', 2), msg('m1', 'moi', 'marie', 'Bonjour', 1)];
  totalCount = 2;
  apiFetch.mockReset();
  apiFetch.mockImplementation(async (path, options) => {
    if (path.startsWith('/api/friends?')) return { items: friends, page: 1, pageSize: 100, totalCount: friends.length };
    if (path === '/api/messages/marie?page=1&pageSize=30') return { items: history, page: 1, pageSize: 30, totalCount };
    if (path === '/api/messages/marie?page=2&pageSize=30') return { items: [msg('m0', 'marie', 'moi', 'Ancien message', 0)], page: 2, pageSize: 30, totalCount };
    if (path === '/api/messages/marie/read') return null;
    if (path === '/api/messages/marie' && options?.method === 'POST') return msg('m3', 'moi', 'marie', options.body.text, 3);
    throw new Error(`Appel inattendu : ${path}`);
  });
});
afterEach(cleanup);

function openPage(path = '/messages/marie') {
  render(<MemoryRouter initialEntries={[path]}><Routes>
    <Route path="/messages" element={<MessagesPage />} />
    <Route path="/messages/:friendId" element={<MessagesPage />} />
  </Routes></MemoryRouter>);
}

it('classe les messages du plus ancien au plus récent, sans doublon', () => {
  const merged = mergeMessages([msg('a', 'x', 'y', 'A', 5)], [msg('b', 'x', 'y', 'B', 1), msg('a', 'x', 'y', 'A', 5)]);
  expect(merged.map((m) => m.id)).toEqual(['b', 'a']);
});

it('affiche les conversations et demande d’en choisir une', async () => {
  openPage('/messages');
  const nav = await screen.findByRole('navigation', { name: 'Messages_Conversations' });
  expect(within(nav).getByRole('link', { name: /marie@test.ca/ })).toHaveAttribute('href', '/messages/marie');
  expect(within(nav).getByRole('link', { name: /julie@test.ca/ })).toBeInTheDocument();
  expect(screen.getByText('Messages_Choose')).toBeInTheDocument();
});

it('affiche le nombre de messages non lus à côté d’un ami', async () => {
  chat.unread = { total: 3, byFriend: { julie: 3 } };
  openPage('/messages');
  const link = await screen.findByRole('link', { name: /julie@test.ca/ });
  expect(within(link).getByText('3')).toBeInTheDocument();
});

it('ouvre une conversation dans l’ordre et la marque lue', async () => {
  openPage();
  await screen.findByText('Salut !');
  const items = screen.getAllByRole('listitem').filter((li) => li.classList.contains('chat-msg'));
  expect(items.map((li) => li.querySelector('p').textContent)).toEqual(['Bonjour', 'Salut !']);
  expect(items[0]).toHaveClass('chat-msg-mine');
  await waitFor(() => expect(apiFetch).toHaveBeenCalledWith('/api/messages/marie/read', { method: 'POST' }));
  expect(chat.refreshUnread).toHaveBeenCalled();
});

it('envoie un message avec Entrée et l’ajoute à la discussion', async () => {
  openPage();
  await screen.findByText('Salut !');
  const box = screen.getByLabelText('Messages_Write_Label|marie@test.ca');
  fireEvent.change(box, { target: { value: '  Ça va ?  ' } });
  expect(screen.getByText('Messages_Count|11|1000')).toBeInTheDocument();
  fireEvent.keyDown(box, { key: 'Enter' });
  expect(await screen.findByText('Ça va ?')).toBeInTheDocument();
  expect(apiFetch).toHaveBeenCalledWith('/api/messages/marie', { method: 'POST', body: { text: 'Ça va ?' } });
  expect(box).toHaveValue('');
});

it('refuse un message vide ou trop long sans appeler l’API', async () => {
  openPage();
  await screen.findByText('Salut !');
  fireEvent.click(screen.getByRole('button', { name: 'Messages_Send' }));
  expect(screen.getByText('Messages_Error_Empty')).toBeInTheDocument();
  fireEvent.change(screen.getByRole('textbox'), { target: { value: 'x'.repeat(1001) } });
  fireEvent.click(screen.getByRole('button', { name: 'Messages_Send' }));
  expect(screen.getByText('Messages_Error_TooLong|1000')).toBeInTheDocument();
  expect(apiFetch.mock.calls.some(([path, options]) => path === '/api/messages/marie' && options?.method === 'POST')).toBe(false);
});

it('affiche un message clair quand l’API répond 403 (pas amis)', async () => {
  const { ApiError } = await import('../../api/client.js');
  openPage();
  await screen.findByText('Salut !');
  apiFetch.mockImplementationOnce(async () => { throw new ApiError(403, null, null); });
  fireEvent.change(screen.getByRole('textbox'), { target: { value: 'Coucou' } });
  fireEvent.click(screen.getByRole('button', { name: 'Messages_Send' }));
  expect(await screen.findByText('Messages_Error_NotFriend')).toBeInTheDocument();
});

it('affiche un message reçu par SignalR sans recharger et l’annonce aux lecteurs d’écran', async () => {
  openPage();
  await screen.findByText('Salut !');
  apiFetch.mockClear();
  act(() => chat.listeners.forEach((listener) => listener(msg('m9', 'marie', 'moi', 'Nouveau !', 9))));
  expect(await screen.findByText('Nouveau !')).toBeInTheDocument();
  expect(screen.getByText('Messages_NewFrom|marie@test.ca|Nouveau !')).toHaveAttribute('aria-live', 'polite');
  await waitFor(() => expect(apiFetch).toHaveBeenCalledWith('/api/messages/marie/read', { method: 'POST' }));
  expect(apiFetch.mock.calls.some(([path]) => path.startsWith('/api/messages/marie?'))).toBe(false);

  act(() => chat.listeners.forEach((listener) => listener(msg('m10', 'julie', 'moi', 'Pour une autre', 10))));
  expect(screen.queryByText('Pour une autre')).not.toBeInTheDocument();
});

it('charge les messages précédents par pages', async () => {
  totalCount = 31;
  openPage();
  await screen.findByText('Salut !');
  fireEvent.click(screen.getByRole('button', { name: 'Messages_Older' }));
  expect(await screen.findByText('Ancien message')).toBeInTheDocument();
  expect(apiFetch).toHaveBeenCalledWith('/api/messages/marie?page=2&pageSize=30');
  expect(screen.queryByRole('button', { name: 'Messages_Older' })).not.toBeInTheDocument();
});

it('refuse une conversation avec quelqu’un qui n’est pas un ami', async () => {
  openPage('/messages/inconnu');
  expect(await screen.findByText('Messages_NotFound')).toBeInTheDocument();
  expect(apiFetch.mock.calls.some(([path]) => path.startsWith('/api/messages/'))).toBe(false);
});

it('ignore la copie SignalR d’un message déjà envoyé depuis cet onglet', async () => {
  openPage();
  await screen.findByText('Salut !');
  fireEvent.change(screen.getByRole('textbox'), { target: { value: 'Ça va ?' } });
  fireEvent.click(screen.getByRole('button', { name: 'Messages_Send' }));
  await screen.findByText('Ça va ?');
  act(() => chat.listeners.forEach((listener) => listener(msg('m3', 'moi', 'marie', 'Ça va ?', 3))));
  expect(screen.getAllByText('Ça va ?')).toHaveLength(1);
  expect(screen.queryByRole('button', { name: 'Messages_Older' })).not.toBeInTheDocument();
});
