// Version fictive de l'API des messages.
import { ApiError } from './client.js';

const ME = 'moi';
const conversations = new Map();
const listeners = new Set();
let nextId = 1;

function message(senderId, recipientId, text, minutesAgo = 0, read = true) {
  return { id: `mock-${nextId++}`, senderId, recipientId, text, sentAt: new Date(Date.now() - minutesAgo * 60000).toISOString(), read };
}

function conversation(friendId) {
  if (!conversations.has(friendId)) {
    const start = Array.from({ length: 35 }, (_, i) => (i % 3 === 0
      ? message(ME, friendId, `Message fictif n° ${i + 1}`, 3000 - i * 60)
      : message(friendId, ME, `Réponse fictive n° ${i + 1}`, 3000 - i * 60)));
    start.push(message(friendId, ME, 'Salut ! Tu as bien dormi ?', 5, false));
    conversations.set(friendId, start);
  }
  return conversations.get(friendId);
}

const wait = (value) => new Promise((resolve) => setTimeout(() => resolve(value), 150));

export const mockMessagesApi = {
  async history(friendId, page = 1, pageSize = 30) {
    const newestFirst = [...conversation(friendId)].reverse();
    return wait({ items: newestFirst.slice((page - 1) * pageSize, page * pageSize), page, pageSize, totalCount: newestFirst.length });
  },
  async send(friendId, text) {
    const clean = text.trim();
    if (!clean || clean.length > 1000) throw new ApiError(400, 'Message invalide (version fictive).', null);
    const sent = message(ME, friendId, clean);
    conversation(friendId).push(sent);
    setTimeout(() => {
      const reply = message(friendId, ME, `Réponse automatique à « ${clean.slice(0, 40)} »`, 0, false);
      conversation(friendId).push(reply);
      listeners.forEach((listener) => listener(reply));
    }, 2000);
    return wait(sent);
  },
  async markRead(friendId) {
    conversation(friendId).forEach((item) => { if (item.senderId === friendId) item.read = true; });
    return wait(null);
  },
  async unreadCount() {
    const byFriend = {};
    for (const [friendId, items] of conversations) {
      const count = items.filter((item) => item.senderId === friendId && !item.read).length;
      if (count) byFriend[friendId] = count;
    }
    return wait({ total: Object.values(byFriend).reduce((sum, n) => sum + n, 0), byFriend });
  }
};

export function subscribeMockHub(listener) {
  listeners.add(listener);
  return () => listeners.delete(listener);
}
