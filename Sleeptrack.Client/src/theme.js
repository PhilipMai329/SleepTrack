// Thème clair ou sombre.
export const THEME_KEY = 'sleeptrack.theme';
const HEADER_COLOR = { light: '#C9A0DC', dark: '#2A2150' };

export function getSavedTheme() {
  const saved = localStorage.getItem(THEME_KEY);
  return saved === 'dark' || saved === 'light' ? saved : null;
}

export function currentTheme() {
  return getSavedTheme() ?? (window.matchMedia?.('(prefers-color-scheme: dark)').matches ? 'dark' : 'light');
}

export function saveTheme(theme) {
  localStorage.setItem(THEME_KEY, theme);
  document.documentElement.dataset.theme = theme;
  for (const meta of document.querySelectorAll('meta[name="theme-color"]')) meta.remove();
  const meta = document.createElement('meta');
  meta.name = 'theme-color';
  meta.content = HEADER_COLOR[theme];
  document.head.appendChild(meta);
}
