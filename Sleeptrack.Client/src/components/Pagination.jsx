// Pagination d'une liste.
import { useTexts } from '../i18n/TextsContext.jsx';
import { lastPage, pageNumbers, pageRange } from '../lib/listQuery.js';

export default function Pagination({ page, pageSize, totalCount, shown, onChange }) {
  const { t } = useTexts();
  if (!totalCount) return null;

  const last = lastPage(totalCount, pageSize);
  const { from, to } = pageRange(page, pageSize, totalCount, shown);

  function go(event, number) {
    event.preventDefault();
    onChange(number);
    window.scrollTo?.({ top: 0 });
  }

  return (
    <nav className="ap-pager" aria-label={t('Pagination_Label')}>
      <p className="ap-muted ap-pager-range" role="status">{t('Pagination_Range', from, to, totalCount)}</p>
      {last > 1 && (
        <ul className="ap-pager-list">
          <li>
            <button type="button" className="ap-pager-btn" disabled={page <= 1} onClick={(event) => go(event, page - 1)}>
              <span aria-hidden="true">‹ </span>{t('Pagination_Previous')}
            </button>
          </li>
          {pageNumbers(page, last).map((number, index) =>
            number === null ? (
              <li key={`gap-${index}`} className="ap-pager-gap" aria-hidden="true">…</li>
            ) : (
              <li key={number}>
                <button type="button" className="ap-pager-btn" aria-current={number === page ? 'page' : undefined}
                  aria-label={t('Pagination_Page', number)} onClick={(event) => go(event, number)}>
                  {number}
                </button>
              </li>
            )
          )}
          <li>
            <button type="button" className="ap-pager-btn" disabled={page >= last} onClick={(event) => go(event, page + 1)}>
              {t('Pagination_Next')}<span aria-hidden="true"> ›</span>
            </button>
          </li>
        </ul>
      )}
    </nav>
  );
}
