// Appels à l'API des messages.
import { apiFetch } from './client.js';
import { mockMessagesApi } from './messagesMock.js';

export const MESSAGES_PAGE_SIZE = 30;
export const MESSAGE_MAX_LENGTH = 1000;
export const useMessagesMock = import.meta.env.VITE_MESSAGES_MOCK === 'true';

export function normalizeUnread(result) {
  if (typeof result === 'number') return { total: result, byFriend: {} };
  return { total: result?.total ?? result?.count ?? 0, byFriend: result?.byFriend ?? {} };
}

const realMessagesApi = {
  history: (friendId, page = 1) =>
    apiFetch(`/api/messages/${friendId}?page=${page}&pageSize=${MESSAGES_PAGE_SIZE}`),
  send: (friendId, text) => apiFetch(`/api/messages/${friendId}`, { method: 'POST', body: { text } }),
  markRead: (friendId) => apiFetch(`/api/messages/${friendId}/read`, { method: 'POST' }),
  unreadCount: async () => normalizeUnread(await apiFetch('/api/messages/unread-count'))
};

export const messagesApi = useMessagesMock ? mockMessagesApi : realMessagesApi;
