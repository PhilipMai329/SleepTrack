// Connexion de la messagerie en temps réel.
import { createContext, useCallback, useContext, useEffect, useMemo, useRef, useState } from 'react';
import { messagesApi } from '../api/messages.js';
import { useAuth } from '../auth/AuthContext.jsx';
import useChatHub from '../lib/useChatHub.js';

const empty = { total: 0, byFriend: {} };
const ChatContext = createContext({
  unread: empty, status: 'offline', refreshUnread: () => {}, subscribe: () => () => {}, setOpenConversation: () => {}
});

export function ChatProvider({ children }) {
  const { user } = useAuth();
  const [unread, setUnread] = useState(empty);
  const listeners = useRef(new Set());
  const openConversation = useRef(null);

  const refreshUnread = useCallback(() => {
    messagesApi.unreadCount().then(setUnread).catch(() => {});
  }, []);

  useEffect(refreshUnread, [refreshUnread]);

  const onMessage = useCallback((message) => {
    listeners.current.forEach((listener) => listener(message));
    const incoming = message.senderId !== user?.id;
    if (incoming && openConversation.current !== message.senderId) refreshUnread();
  }, [user?.id, refreshUnread]);

  const status = useChatHub(onMessage, refreshUnread);

  const value = useMemo(() => ({
    unread,
    status,
    refreshUnread,
    subscribe: (listener) => {
      listeners.current.add(listener);
      return () => listeners.current.delete(listener);
    },
    setOpenConversation: (friendId) => { openConversation.current = friendId; }
  }), [unread, status, refreshUnread]);

  return <ChatContext.Provider value={value}>{children}</ChatContext.Provider>;
}

export function useChat() {
  return useContext(ChatContext);
}
