// Mise en forme des dates et des durées.
export function parseDate(iso) {
  const [year, month, day] = iso.split('-').map(Number);
  return new Date(year, month - 1, day);
}

export function addDays(date, days) {
  const copy = new Date(date);
  copy.setDate(copy.getDate() + days);
  return copy;
}

export function toIsoDate(date) {
  const month = String(date.getMonth() + 1).padStart(2, '0');
  const day = String(date.getDate()).padStart(2, '0');
  return `${date.getFullYear()}-${month}-${day}`;
}

export function shortDate(date, language) {
  return new Intl.DateTimeFormat(language, { day: 'numeric', month: 'short' }).format(date);
}

export function longDate(date, language) {
  return new Intl.DateTimeFormat(language, { day: 'numeric', month: 'long' }).format(date);
}

export function weekdayDate(date, language) {
  return new Intl.DateTimeFormat(language, { weekday: 'long', day: 'numeric', month: 'long' }).format(date);
}

export function nightRange(iso, language, t, key = 'Dashboard_NightOfRange') {
  const wake = parseDate(iso);
  const bed = addDays(wake, -1);
  const start =
    bed.getMonth() === wake.getMonth()
      ? new Intl.DateTimeFormat(language, { day: 'numeric' }).format(bed)
      : shortDate(bed, language);
  return t(key, start, shortDate(wake, language));
}

export function weekdayShortDate(date, language) {
  return new Intl.DateTimeFormat(language, { weekday: 'short', day: 'numeric', month: 'short' }).format(date);
}

export function capitalShortDate(date, language) {
  const text = weekdayShortDate(date, language);
  return text.charAt(0).toLocaleUpperCase(language) + text.slice(1);
}

export function isSingular(count, language) {
  return new Intl.PluralRules(language).select(count) === 'one';
}

export function monthName(date, language) {
  return new Intl.DateTimeFormat(language, { month: 'long' }).format(date);
}

export function clock(decimalHour, t) {
  let minutes = Math.round(decimalHour * 60) % (24 * 60);
  if (minutes < 0) minutes += 24 * 60;
  return t('Format_Clock', Math.floor(minutes / 60), String(minutes % 60).padStart(2, '0'));
}

export function duration(hours, t) {
  const minutes = Math.round(hours * 60);
  return t('Format_Duration', Math.floor(minutes / 60), String(minutes % 60).padStart(2, '0'));
}

export function decimal(value, language, digits = 1) {
  return new Intl.NumberFormat(language, { maximumFractionDigits: digits }).format(value);
}

export function fullDate(date, language) {
  return new Intl.DateTimeFormat(language, { day: 'numeric', month: 'long', year: 'numeric' }).format(date);
}

function withFirst(parts, date, language) {
  return parts
    .map((part) => (part.type === 'day' && language === 'fr' && date.getDate() === 1 ? '1er' : part.value))
    .join('');
}

export function mediumDate(date, language) {
  const format = new Intl.DateTimeFormat(language, { day: 'numeric', month: 'short', year: 'numeric' });
  return withFirst(format.formatToParts(date), date, language);
}

export function periodParts(start, end, language) {
  const sameYear = start.getFullYear() === end.getFullYear();
  const options = sameYear && start.getMonth() === end.getMonth() && language !== 'en'
    ? { day: 'numeric' }
    : sameYear
      ? { day: 'numeric', month: 'long' }
      : { day: 'numeric', month: 'long', year: 'numeric' };
  const first = withFirst(new Intl.DateTimeFormat(language, options).formatToParts(start), start, language);
  const last = withFirst(
    new Intl.DateTimeFormat(language, { day: 'numeric', month: 'long', year: 'numeric' }).formatToParts(end),
    end,
    language
  );
  return [first, last];
}

export function apiDate(value) {
  return /^\d{4}-\d{2}-\d{2}$/.test(value) ? parseDate(value) : new Date(value);
}
