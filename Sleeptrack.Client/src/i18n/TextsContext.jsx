// Textes traduits de l'interface.
import { createContext, useCallback, useContext, useEffect, useState } from 'react';
import { apiFetch, getLanguage, saveLanguage } from '../api/client.js';

const TextsContext = createContext(null);

export function TextsProvider({ children }) {
  const [language, setLanguageState] = useState(getLanguage);
  const [texts, setTexts] = useState(null);
  const [failed, setFailed] = useState(false);

  useEffect(() => {
    let cancelled = false;
    setFailed(false);
    apiFetch('/api/texts')
      .then((data) => {
        if (cancelled) return;
        setTexts(data.texts);
        document.documentElement.lang = data.language;
      })
      .catch(() => !cancelled && setFailed(true));
    return () => {
      cancelled = true;
    };
  }, [language]);

  const setLanguage = useCallback((code) => {
    saveLanguage(code);
    setLanguageState(code);
  }, []);

  const t = useCallback(
    (key, ...args) => {
      const value = texts?.[key] ?? key;
      return value.replace(/\{(\d+)\}/g, (match, index) => (args[index] ?? match).toString());
    },
    [texts]
  );

  if (failed) {
    return (
      <main className="ap-main" role="alert">
        <p>SleepTrack est momentanément indisponible. Actualisez la page dans quelques instants.</p>
        <p lang="en">SleepTrack is temporarily unavailable. Refresh the page in a moment.</p>
      </main>
    );
  }
  if (!texts) return null;

  return <TextsContext.Provider value={{ t, language, setLanguage }}>{children}</TextsContext.Provider>;
}

export function useTexts() {
  return useContext(TextsContext);
}
