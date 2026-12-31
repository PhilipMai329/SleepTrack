// Tests de la page Amis.
import { cleanup, fireEvent, render, screen, waitFor, within } from '@testing-library/react';
import { MemoryRouter } from 'react-router';
import { afterEach, beforeEach, expect, it, vi } from 'vitest';
import FriendsPage from './FriendsPage.jsx';
import { apiFetch, ApiError } from '../../api/client.js';

const { badge } = vi.hoisted(() => ({ badge: { pending: 0, refresh: vi.fn() } }));

vi.mock('../../api/client.js', () => {
  class ApiError extends Error {
    constructor(status, title, body) { super(title); this.status = status; this.title = title; this.body = body; }
  }
  return { apiFetch: vi.fn(), ApiError };
});
vi.mock('../../i18n/TextsContext.jsx', () => ({
  useTexts: () => ({ language: 'fr', t: (key, ...args) => [key, ...args].join('|') })
}));
vi.mock('../../components/FriendRequestsContext.jsx', () => ({ useFriendRequests: () => badge }));

let friends;
let received;
let sent;
const page = (items) => ({ items, page: 1, pageSize: 20, totalCount: items.length });

beforeEach(() => {
  friends = [{ id: 'f1', userId: 'u1', email: 'ami@test.ca', since: '2026-11-20T12:00:00Z' }];
  received = [{ id: 'r1', userId: 'u2', email: 'recu@test.ca', direction: 'Received', createdAt: '2026-12-01T12:00:00Z' }];
  sent = [{ id: 's1', userId: 'u3', email: 'envoye@test.ca', direction: 'Sent', createdAt: '2026-12-02T12:00:00Z' }];
  badge.refresh.mockReset();
  apiFetch.mockReset();
  apiFetch.mockImplementation(async (path, options) => {
    const method = options?.method ?? 'GET';
    if (method === 'GET' && path.startsWith('/api/friends?')) return page(friends);
    if (method === 'GET' && path.includes('direction=Received')) return page(received);
    if (method === 'GET' && path.includes('direction=Sent')) return page(sent);
    if (path === '/api/friends/requests' && method === 'POST') {
      sent = [...sent, { id: 's2', userId: 'u4', email: options.body.email, direction: 'Sent', createdAt: '2026-12-03T12:00:00Z' }];
      return { message: 'Friends_RequestSent' };
    }
    if (path === '/api/friends/requests/r1/accept') {
      received = [];
      friends = [...friends, { id: 'f2', userId: 'u2', email: 'recu@test.ca', since: '2026-12-03T12:00:00Z' }];
      return friends[1];
    }
    if (path === '/api/friends/requests/r1/decline') { received = []; return null; }
    if (method === 'DELETE' && path === '/api/friends/s1') { sent = sent.filter((r) => r.id !== 's1'); return null; }
    if (method === 'DELETE' && path === '/api/friends/f1') { friends = friends.filter((f) => f.id !== 'f1'); return null; }
    throw new Error(`Appel inattendu : ${method} ${path}`);
  });
  Object.defineProperty(HTMLDialogElement.prototype, 'showModal', { configurable: true, value() { this.setAttribute('open', ''); } });
  Object.defineProperty(HTMLDialogElement.prototype, 'close', { configurable: true, value() { this.removeAttribute('open'); } });
});
afterEach(() => {
  cleanup();
  delete HTMLDialogElement.prototype.showModal;
  delete HTMLDialogElement.prototype.close;
});

async function openPage() {
  render(<MemoryRouter initialEntries={['/amis']}><FriendsPage /></MemoryRouter>);
  await screen.findByRole('heading', { name: 'Friends_Title' });
  await screen.findByRole('cell', { name: 'ami@test.ca' });
}

const section = (name) => screen.getByRole('region', { name: new RegExp(`^${name}`) });

it('affiche les amis, les demandes reçues et les demandes envoyées', async () => {
  await openPage();
  expect(within(section('Friends_List_Title')).getByRole('cell', { name: 'ami@test.ca' })).toBeInTheDocument();
  expect(within(section('Friends_Received_Title')).getByRole('cell', { name: 'recu@test.ca' })).toBeInTheDocument();
  expect(within(section('Friends_Sent_Title')).getByRole('cell', { name: 'envoye@test.ca' })).toBeInTheDocument();
  expect(apiFetch).toHaveBeenCalledWith('/api/friends?page=1&pageSize=20');
  expect(apiFetch).toHaveBeenCalledWith('/api/friends/requests?direction=Received&page=1&pageSize=5');
});

it('envoie une demande par courriel et ajoute la demande à la liste sans recharger la page', async () => {
  await openPage();
  fireEvent.change(screen.getByLabelText('Friends_Email'), { target: { value: ' nouveau@test.ca ' } });
  fireEvent.click(screen.getByRole('button', { name: 'Friends_Send' }));
  expect(await screen.findByText('Friends_RequestSent')).toBeInTheDocument();
  expect(apiFetch).toHaveBeenCalledWith('/api/friends/requests', { method: 'POST', body: { email: 'nouveau@test.ca' } });
  expect(await within(section('Friends_Sent_Title')).findByRole('cell', { name: 'nouveau@test.ca' })).toBeInTheDocument();
  expect(screen.getByLabelText('Friends_Email')).toHaveValue('');
});

it('refuse un courriel vide sans appeler l’API et affiche l’erreur de l’API sous le champ', async () => {
  await openPage();
  fireEvent.click(screen.getByRole('button', { name: 'Friends_Send' }));
  expect(await screen.findByText('Friends_Email_Required')).toBeInTheDocument();
  expect(apiFetch.mock.calls.some(([, options]) => options?.method === 'POST')).toBe(false);

  apiFetch.mockImplementationOnce(async () => {
    throw new ApiError(400, 'Erreur', { errors: { Email: ['Friends_Error_Self'] } });
  });
  fireEvent.change(screen.getByLabelText('Friends_Email'), { target: { value: 'moi@test.ca' } });
  fireEvent.click(screen.getByRole('button', { name: 'Friends_Send' }));
  expect(await screen.findByText('Friends_Error_Self')).toBeInTheDocument();
  expect(screen.getByLabelText('Friends_Email')).toHaveAttribute('aria-invalid', 'true');
});

it('accepte une demande reçue : elle passe dans la liste des amis et la pastille du menu est mise à jour', async () => {
  await openPage();
  fireEvent.click(within(section('Friends_Received_Title')).getByRole('button', { name: /^Friends_Accept/ }));
  expect(await screen.findByText('Friends_Accepted|recu@test.ca')).toBeInTheDocument();
  expect(await within(section('Friends_List_Title')).findByRole('cell', { name: 'recu@test.ca' })).toBeInTheDocument();
  expect(within(section('Friends_Received_Title')).getByText('Friends_Received_Empty')).toBeInTheDocument();
  expect(badge.refresh).toHaveBeenCalled();
});

it('refuse une demande reçue', async () => {
  await openPage();
  fireEvent.click(within(section('Friends_Received_Title')).getByRole('button', { name: /^Friends_Decline/ }));
  expect(await screen.findByText('Friends_Declined|recu@test.ca')).toBeInTheDocument();
  expect(apiFetch).toHaveBeenCalledWith('/api/friends/requests/r1/decline', { method: 'POST' });
  expect(within(section('Friends_Received_Title')).getByText('Friends_Received_Empty')).toBeInTheDocument();
  expect(within(section('Friends_List_Title')).queryByRole('cell', { name: 'recu@test.ca' })).not.toBeInTheDocument();
});

it('annule une demande envoyée', async () => {
  await openPage();
  fireEvent.click(within(section('Friends_Sent_Title')).getByRole('button', { name: /^Friends_CancelRequest/ }));
  expect(await screen.findByText('Friends_Cancelled|envoye@test.ca')).toBeInTheDocument();
  expect(apiFetch).toHaveBeenCalledWith('/api/friends/s1', { method: 'DELETE' });
  expect(within(section('Friends_Sent_Title')).getByText('Friends_Sent_Empty')).toBeInTheDocument();
});

it('demande une confirmation avant de retirer un ami, et n’appelle rien si on annule', async () => {
  await openPage();
  fireEvent.click(within(section('Friends_List_Title')).getByRole('button', { name: /^Friends_Remove/ }));
  const dialog = screen.getByRole('dialog');
  expect(dialog).toHaveAttribute('open');
  expect(within(dialog).getByText('Friends_Remove_Title|ami@test.ca')).toBeInTheDocument();
  fireEvent.click(within(dialog).getByRole('button', { name: 'Common_Cancel' }));
  expect(dialog).not.toHaveAttribute('open');
  expect(apiFetch.mock.calls.some(([, options]) => options?.method === 'DELETE')).toBe(false);

  fireEvent.click(within(section('Friends_List_Title')).getByRole('button', { name: /^Friends_Remove/ }));
  fireEvent.click(within(screen.getByRole('dialog')).getByRole('button', { name: 'Web_Confirm' }));
  expect(await screen.findByText('Friends_Removed|ami@test.ca')).toBeInTheDocument();
  expect(apiFetch).toHaveBeenCalledWith('/api/friends/f1', { method: 'DELETE' });
  await waitFor(() => expect(screen.getByText('Friends_List_Empty')).toBeInTheDocument());
});

it('affiche la pagination quand il y a plus d’une page de demandes', async () => {
  received = Array.from({ length: 5 }, (_, i) => ({ id: `r${i + 10}`, userId: `x${i}`, email: `r${i}@test.ca`, direction: 'Received', createdAt: '2026-12-01T12:00:00Z' }));
  const original = apiFetch.getMockImplementation();
  apiFetch.mockImplementation(async (path, options) =>
    path.includes('direction=Received') ? { items: received, page: 1, pageSize: 5, totalCount: 12 } : original(path, options));
  await openPage();
  const requests = section('Friends_Received_Title');
  fireEvent.click(within(requests).getByRole('button', { name: 'Pagination_Page|2' }));
  await waitFor(() => expect(apiFetch).toHaveBeenCalledWith('/api/friends/requests?direction=Received&page=2&pageSize=5'));
});

it('propose d’écrire à un ami depuis la liste', async () => {
  await openPage();
  const write = within(section('Friends_List_Title')).getByRole('link', { name: /^Messages_Write/ });
  expect(write).toHaveAttribute('href', '/messages/u1');
});
