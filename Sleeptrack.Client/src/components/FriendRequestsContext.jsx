// Nombre de demandes d'ami reçues.
import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { apiFetch } from '../api/client.js';

const FriendRequestsContext = createContext({ pending: 0, refresh: () => {} });

export function FriendRequestsProvider({ children }) {
  const [pending, setPending] = useState(0);

  const refresh = useCallback(() => {
    apiFetch('/api/friends/requests?direction=Received&pageSize=1')
      .then((requests) => setPending(requests?.totalCount ?? 0))
      .catch(() => {});
  }, []);

  useEffect(refresh, [refresh]);

  return <FriendRequestsContext.Provider value={{ pending, refresh }}>{children}</FriendRequestsContext.Provider>;
}

export function useFriendRequests() {
  return useContext(FriendRequestsContext);
}
