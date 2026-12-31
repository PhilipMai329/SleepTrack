// Chargement des nuits et des habitudes.
import { apiFetch } from '../../api/client.js';

export const RECENT_ENTRIES = 100;

export async function loadEntriesForForm(path, id) {
  const recent = (await apiFetch(`${path}?pageSize=${RECENT_ENTRIES}`)).items;
  if (!id || recent.some((entry) => entry.id === id)) return recent;
  try {
    return [...recent, await apiFetch(`${path}/${encodeURIComponent(id)}`)];
  } catch (error) {
    if (error.status === 404 || error.status === 400) return recent;
    throw error;
  }
}
