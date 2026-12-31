// Appels à l'API.
const TOKEN_KEY = 'sleeptrack.token';
const LANGUAGE_KEY = 'sleeptrack.lang';
const DEVICE_KEY = 'sleeptrack.device';

export const LANGUAGES = [
  { code: 'fr', name: 'Français' },
  { code: 'en', name: 'English' },
  { code: 'es', name: 'Español' }
];

export function getToken() {
  return sessionStorage.getItem(TOKEN_KEY) ?? localStorage.getItem(TOKEN_KEY);
}

export function setToken(token, remember) {
  const keep = remember ?? localStorage.getItem(TOKEN_KEY) != null;
  sessionStorage.removeItem(TOKEN_KEY);
  localStorage.removeItem(TOKEN_KEY);
  if (token) (keep ? localStorage : sessionStorage).setItem(TOKEN_KEY, token);
}

export function getDeviceToken() {
  return localStorage.getItem(DEVICE_KEY);
}

export function setDeviceToken(token) {
  if (token) localStorage.setItem(DEVICE_KEY, token);
}

export function getLanguage() {
  const saved = localStorage.getItem(LANGUAGE_KEY);
  if (LANGUAGES.some((language) => language.code === saved)) return saved;
  const browser = (navigator.language || 'fr').slice(0, 2);
  return LANGUAGES.some((language) => language.code === browser) ? browser : 'fr';
}

export function saveLanguage(code) {
  localStorage.setItem(LANGUAGE_KEY, code);
}

export class ApiError extends Error {
  constructor(status, title, body) {
    super(title || `HTTP ${status}`);
    this.status = status;
    this.title = title;
    this.body = body;
  }
}

let onUnauthorized = () => {};
export function setUnauthorizedHandler(handler) {
  onUnauthorized = handler;
}

export async function apiFetch(path, { method = 'GET', body, signal } = {}) {
  const headers = { Accept: 'application/json', 'Accept-Language': getLanguage() };
  const token = getToken();
  if (token) headers.Authorization = `Bearer ${token}`;
  if (body !== undefined) headers['Content-Type'] = 'application/json';

  let response;
  try {
    response = await fetch(path, {
      method,
      headers,
      body: body === undefined ? undefined : JSON.stringify(body),
      signal
    });
  } catch (error) {
    if (error.name === 'AbortError') throw error;
    throw new ApiError(0, null, null);
  }

  const text = await response.text();
  const data = text ? JSON.parse(text) : null;

  if (response.status === 401 && token) {
    setToken(null);
    onUnauthorized();
  }
  if (!response.ok) {
    throw new ApiError(response.status, data?.title, data);
  }
  return data;
}
