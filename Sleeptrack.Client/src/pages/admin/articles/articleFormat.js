// Dates des articles.
function utcDate(date, language, month) {
  const parts = new Intl.DateTimeFormat(language, { day: 'numeric', month, year: 'numeric', timeZone: 'UTC' }).formatToParts(date);
  return parts.map((part) => (part.type === 'day' && language === 'fr' && date.getUTCDate() === 1 ? '1er' : part.value)).join('');
}

export function utcDay(iso, language, size = 'short') {
  return utcDate(new Date(iso), language, size === 'long' ? 'long' : 'short');
}

export function utcDateTime(iso, language, size, t) {
  const date = new Date(iso);
  const day = utcDate(date, language, size === 'long' ? 'long' : 'short');
  if (!t) return `${day} · ${String(date.getUTCHours()).padStart(2, '0')}:${String(date.getUTCMinutes()).padStart(2, '0')}`;
  return `${day} · ${t('Format_Clock', date.getUTCHours(), String(date.getUTCMinutes()).padStart(2, '0'))}`;
}
