// Liste paginée de l'API.
import { useEffect } from 'react';
import { useSearchParams } from 'react-router';
import { apiFetch } from '../api/client.js';
import { usePageData } from './usePageData.js';
import { apiListUrl, lastPage, listSearch, readFilters, readPage } from './listQuery.js';

export function usePagedList(path, filters, options = {}) {
  const [searchParams, setSearchParams] = useSearchParams();
  const page = readPage(searchParams);
  const values = readFilters(searchParams, filters);
  const keep = options.keep ?? {};
  const url = apiListUrl(path, page, values, filters, options.extra);
  const select = options.select ?? ((data) => data);
  const data = usePageData(() => (options.load ? options.load(url) : apiFetch(url)), [url]);
  const result = data.data ? select(data.data) : null;

  const total = result?.totalCount;
  const items = result?.items?.length;
  useEffect(() => {
    if (total == null || items !== 0 || page === 1) return;
    const last = lastPage(total);
    if (page > last) setSearchParams(listSearch(last, values, filters, keep), { replace: true });
  }, [total, items, page]);

  return {
    ...data,
    list: result,
    page,
    values,
    setFilters: (next) => setSearchParams(listSearch(1, next, filters, keep)),
    setPage: (next) => setSearchParams(listSearch(next, values, filters, keep))
  };
}
