// Chargement des données d'une page.
import { useCallback, useEffect, useRef, useState } from 'react';
import { useTexts } from '../i18n/TextsContext.jsx';

export function usePageData(load, dependencies = []) {
  const { language } = useTexts();
  const loader = useRef(load);
  loader.current = load;
  const request = useRef(0);
  const [state, setState] = useState({ data: null, error: null, loading: true });

  const reload = useCallback(async () => {
    const currentRequest = ++request.current;
    setState((current) => ({ ...current, loading: true }));
    try {
      const data = await loader.current();
      if (request.current === currentRequest) setState({ data, error: null, loading: false });
      return data;
    } catch (error) {
      if (request.current === currentRequest) setState({ data: null, error, loading: false });
    }
  }, []);

  useEffect(() => {
    reload();
    return () => { request.current += 1; };
  }, [reload, language, ...dependencies]);
  return { ...state, reload, setData: (data) => setState((s) => ({ ...s, data })) };
}
