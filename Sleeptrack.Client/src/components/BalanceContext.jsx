// Solde de crédits de l'en-tête.
import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { apiFetch } from '../api/client.js';

const BalanceContext = createContext({ balance: null, refresh: () => {} });

export function BalanceProvider({ children }) {
  const [balance, setBalance] = useState(null);

  const refresh = useCallback(() => {
    apiFetch('/api/credits?pageSize=1')
      .then((credits) => setBalance(credits.balance))
      .catch(() => {});
  }, []);

  useEffect(refresh, [refresh]);

  return <BalanceContext.Provider value={{ balance, refresh }}>{children}</BalanceContext.Provider>;
}

export function useBalance() {
  return useContext(BalanceContext);
}
