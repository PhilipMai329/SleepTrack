// Filtres d'une liste.
import { useState } from 'react';
import { useTexts } from '../i18n/TextsContext.jsx';
import { hasFilters } from '../lib/listQuery.js';

export default function ListFilters({ filters, values, onApply, label }) {
  const { t } = useTexts();
  const [draft, setDraft] = useState(values);
  const idOf = (filter) => `lf-${filter.name}`;

  function submit(event) {
    event.preventDefault();
    onApply(draft);
  }

  function clear() {
    const empty = Object.fromEntries(filters.map((filter) => [filter.name, '']));
    setDraft(empty);
    onApply(empty);
  }

  return (
    <form className="ad-filter list-filters" role="search" aria-label={label ?? t('Filters_Label')} onSubmit={submit}>
      {filters.map((filter) => (
        <div key={filter.name} className="ap-field">
          <label htmlFor={idOf(filter)}>{t(filter.label)}</label>
          {filter.type === 'select' ? (
            <select id={idOf(filter)} className="ap-input" value={draft[filter.name] ?? ''}
              onChange={(event) => setDraft({ ...draft, [filter.name]: event.target.value })}>
              <option value="">{t(filter.allLabel ?? 'Filters_All')}</option>
              {filter.options.map((option) => (
                <option key={option.value} value={option.value}>{t(option.label)}</option>
              ))}
            </select>
          ) : (
            <input id={idOf(filter)} className="ap-input" type={filter.type === 'date' ? 'date' : 'search'}
              value={draft[filter.name] ?? ''} maxLength={filter.type === 'text' ? filter.maxLength ?? 200 : undefined}
              onChange={(event) => setDraft({ ...draft, [filter.name]: event.target.value })} />
          )}
        </div>
      ))}
      <button type="submit" className="ap-btn ap-btn-line">{t('Filters_Apply')}</button>
      {hasFilters(values) && (
        <button type="button" className="ap-link" onClick={clear}>{t('Filters_Clear')}</button>
      )}
    </form>
  );
}
