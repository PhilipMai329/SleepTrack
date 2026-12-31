// Page et filtres d'une liste dans l'adresse.
export const PAGE_SIZE = 20;

const DATE = /^\d{4}-\d{2}-\d{2}$/;

function cleanValue(filter, raw) {
  const value = (raw ?? '').trim();
  if (!value) return '';
  if (filter.type === 'date') return DATE.test(value) ? value : '';
  if (filter.type === 'select') return filter.options.some((option) => option.value === value) ? value : '';
  return value.slice(0, filter.maxLength ?? 200);
}

export function readPage(searchParams) {
  const page = Number(searchParams.get('page'));
  return Number.isInteger(page) && page >= 1 ? page : 1;
}

export function readFilters(searchParams, filters) {
  return Object.fromEntries(filters.map((filter) => [filter.name, cleanValue(filter, searchParams.get(filter.name))]));
}

export function listSearch(page, values, filters, keep = {}) {
  const params = new URLSearchParams();
  for (const [name, value] of Object.entries(keep)) {
    if (value) params.set(name, value);
  }
  for (const filter of filters) {
    const value = cleanValue(filter, values[filter.name]);
    if (value) params.set(filter.name, value);
  }
  if (page > 1) params.set('page', String(page));
  return params;
}

export function apiListUrl(path, page, values, filters, extra = {}) {
  const params = new URLSearchParams({ page: String(page), pageSize: String(PAGE_SIZE) });
  for (const filter of filters) {
    const value = cleanValue(filter, values[filter.name]);
    if (value) params.set(filter.api, value);
  }
  for (const [name, value] of Object.entries(extra)) {
    if (value) params.set(name, value);
  }
  return `${path}?${params}`;
}

export const hasFilters = (values) => Object.values(values).some(Boolean);

export const lastPage = (totalCount, pageSize = PAGE_SIZE) => Math.max(1, Math.ceil(totalCount / pageSize));

export function pageRange(page, pageSize, totalCount, shown) {
  if (totalCount === 0 || shown === 0) return { from: 0, to: 0 };
  const from = (page - 1) * pageSize + 1;
  return { from, to: from + shown - 1 };
}

export function pageNumbers(page, last) {
  const numbers = [];
  for (let number = 1; number <= last; number += 1) {
    if (number === 1 || number === last || Math.abs(number - page) <= 2) {
      numbers.push(number);
    } else if (numbers[numbers.length - 1] !== null) {
      numbers.push(null);
    }
  }
  return numbers;
}
