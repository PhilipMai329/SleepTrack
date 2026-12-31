// Assistant d'aide.
import { useEffect, useId, useRef, useState } from 'react';
import { apiFetch } from '../api/client.js';
import { useTexts } from '../i18n/TextsContext.jsx';
import './HelpAssistant.css';

const DEFAULT_MAXIMUM_LENGTH = 600;
const TIMEOUT_MS = 35000;

export default function HelpAssistant() {
  const { t, language } = useTexts();
  const id = useId();
  const dialogRef = useRef(null);
  const launcherRef = useRef(null);
  const questionRef = useRef(null);
  const transcriptRef = useRef(null);
  const requestRef = useRef(null);
  const configLoaded = useRef(false);
  const [maximumLength, setMaximumLength] = useState(DEFAULT_MAXIMUM_LENGTH);
  const [messages, setMessages] = useState([]);
  const [question, setQuestion] = useState('');
  const [sending, setSending] = useState(false);

  useEffect(() => {
    requestRef.current?.abort();
    requestRef.current = null;
    setMessages([]);
    setSending(false);
  }, [language]);

  useEffect(() => () => requestRef.current?.abort(), []);

  useEffect(() => {
    if (transcriptRef.current) transcriptRef.current.scrollTop = transcriptRef.current.scrollHeight;
  }, [messages, sending]);

  function openDialog() {
    dialogRef.current?.showModal();
    if (configLoaded.current) return;
    configLoaded.current = true;
    apiFetch('/api/assistant')
      .then((config) => setMaximumLength(config.maximumLength))
      .catch(() => { configLoaded.current = false; });
  }

  function handleClose() {
    requestRef.current?.abort();
    requestRef.current = null;
    setSending(false);
    launcherRef.current?.focus();
  }

  async function sendQuestion(event) {
    event.preventDefault();
    const text = question.trim();
    if (sending || text.length < 3) return;
    setMessages((previous) => [...previous, { role: 'user', text }]);
    setQuestion('');
    setSending(true);

    const controller = new AbortController();
    requestRef.current = controller;
    let timedOut = false;
    const timer = setTimeout(() => { timedOut = true; controller.abort(); }, TIMEOUT_MS);
    try {
      const answer = await apiFetch('/api/assistant', { method: 'POST', body: { question: text }, signal: controller.signal });
      if (requestRef.current !== controller) return;
      setMessages((previous) => [...previous, { role: 'assistant', text: answer.answer, sources: answer.sources ?? [] }]);
    } catch (error) {
      if (requestRef.current !== controller || (error.name === 'AbortError' && !timedOut)) return;
      setMessages((previous) => [...previous, { role: 'assistant', text: error.title || t('Assistant_Unavailable') }]);
    } finally {
      clearTimeout(timer);
      if (requestRef.current === controller) {
        requestRef.current = null;
        setSending(false);
      }
    }
    questionRef.current?.focus();
  }

  return (
    <>
      <button ref={launcherRef} type="button" className="help-assistant-launcher"
        onClick={openDialog} aria-haspopup="dialog" aria-controls={id}>
        <span aria-hidden="true">?</span> {t('Assistant_Open')}
      </button>
      <dialog ref={dialogRef} id={id} className="help-assistant-dialog"
        aria-labelledby={`${id}-title`} aria-describedby={`${id}-disclaimer`} onClose={handleClose}>
        <header className="help-assistant-header">
          <h2 id={`${id}-title`}>{t('Assistant_Title')}</h2>
          <button type="button" className="help-assistant-close" aria-label={t('Assistant_Close')}
            onClick={() => dialogRef.current?.close()} autoFocus>
            <span aria-hidden="true">×</span>
          </button>
        </header>
        <p id={`${id}-disclaimer`} className="help-assistant-disclaimer">{t('Assistant_Disclaimer')}</p>
        <div ref={transcriptRef} className="help-assistant-messages" role="log" aria-live="polite"
          aria-relevant="additions" aria-label={t('Assistant_Messages')}>
          <p className="help-assistant-welcome">{t('Assistant_Welcome')}</p>
          {messages.map((message, index) => (
            <div key={index} className={`help-assistant-message help-assistant-${message.role}`}>
              <strong>{message.role === 'user' ? t('Assistant_You') : t('Assistant_Assistant')}</strong>
              <p>{message.text}</p>
              {message.sources?.length > 0 && <small>{t('Assistant_Sources')} : {message.sources.join(', ')}</small>}
            </div>
          ))}
        </div>
        <p role="status" className="help-assistant-status">{sending ? t('Assistant_Sending') : ''}</p>
        <form onSubmit={sendQuestion} className="help-assistant-form">
          <label htmlFor={`${id}-question`}>{t('Assistant_Question')}</label>
          <textarea ref={questionRef} id={`${id}-question`} value={question}
            onChange={(event) => setQuestion(event.target.value)} placeholder={t('Assistant_Placeholder')}
            required minLength={3} maxLength={maximumLength} aria-describedby={`${id}-privacy`} rows={2} />
          <button type="submit" disabled={sending || question.trim().length < 3}>{t('Assistant_Send')}</button>
        </form>
        <p id={`${id}-privacy`} className="help-assistant-privacy">{t('Assistant_Privacy')}</p>
      </dialog>
    </>
  );
}
