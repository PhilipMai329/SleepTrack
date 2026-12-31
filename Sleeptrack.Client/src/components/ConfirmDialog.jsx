// Fenêtre de confirmation.
import { useEffect, useRef } from 'react';
import { useTexts } from '../i18n/TextsContext.jsx';

export default function ConfirmDialog({ open, title, children, busy, onCancel, onConfirm }) {
  const ref = useRef(null);
  const { t } = useTexts();
  useEffect(() => {
    const dialog = ref.current;
    if (open && !dialog.open) dialog.showModal();
    if (!open && dialog.open) dialog.close();
  }, [open]);
  return <dialog ref={ref} className="confirm-dialog" aria-labelledby="confirm-title" onCancel={(event) => { event.preventDefault(); if (!busy) onCancel(); }}>
    <h2 id="confirm-title" className="ap-h2">{title}</h2>
    <div className="confirm-body">{children}</div>
    <div className="ap-row"><button type="button" className="ap-btn ap-btn-line" disabled={busy} onClick={onCancel} autoFocus>{t('Common_Cancel')}</button><button type="button" className="ap-btn ap-btn-main" disabled={busy} onClick={onConfirm}>{t(busy ? 'Web_Saving' : 'Web_Confirm')}</button></div>
  </dialog>;
}
