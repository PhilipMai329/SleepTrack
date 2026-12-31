// Message de résultat.
export default function StatusAlert({ kind = 'ok', children, style }) {
  return (
    <div className={`ap-alert ap-alert-${kind}`} role={kind === 'err' ? 'alert' : 'status'} style={style}>
      {kind === 'ok' ? (
        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9" /><path d="m8 12.5 2.8 2.8L16.5 9.5" /></svg>
      ) : (
        <svg width="20" height="20" viewBox="0 0 24 24" fill="none" stroke="currentColor" strokeWidth="2" strokeLinecap="round" strokeLinejoin="round" aria-hidden="true"><circle cx="12" cy="12" r="9" /><path d="M12 7.5v5.5M12 16.5h.01" /></svg>
      )}
      <div>{typeof children === 'string' ? <p style={{ fontWeight: 600 }}>{children}</p> : children}</div>
    </div>
  );
}
