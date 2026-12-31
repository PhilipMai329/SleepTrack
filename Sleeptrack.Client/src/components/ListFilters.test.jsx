// Tests des filtres d'une liste.
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import ListFilters from './ListFilters.jsx';

vi.mock('../i18n/TextsContext.jsx', () => ({ useTexts: () => ({ language: 'fr', t: (key) => key }) }));
afterEach(cleanup);

const FILTERS = [
  { name: 'du', api: 'from', type: 'date', label: 'Filters_From' },
  { name: 'statut', api: 'status', type: 'select', label: 'Web_Status',
    options: [{ value: 'Paid', label: 'Web_OrderStatus_Paid' }, { value: 'Failed', label: 'Web_OrderStatus_Failed' }] }
];

it('n’applique les filtres qu’au clic sur Filtrer', () => {
  const onApply = vi.fn();
  render(<ListFilters filters={FILTERS} values={{ du: '', statut: '' }} onApply={onApply} />);
  fireEvent.change(screen.getByLabelText('Filters_From'), { target: { value: '2026-01-05' } });
  fireEvent.change(screen.getByLabelText('Web_Status'), { target: { value: 'Paid' } });
  expect(onApply).not.toHaveBeenCalled();
  fireEvent.click(screen.getByRole('button', { name: 'Filters_Apply' }));
  expect(onApply).toHaveBeenCalledWith({ du: '2026-01-05', statut: 'Paid' });
});

it('affiche les valeurs de l’adresse et les efface toutes', () => {
  const onApply = vi.fn();
  render(<ListFilters filters={FILTERS} values={{ du: '2026-01-05', statut: 'Failed' }} onApply={onApply} />);
  expect(screen.getByLabelText('Filters_From')).toHaveValue('2026-01-05');
  expect(screen.getByLabelText('Web_Status')).toHaveValue('Failed');
  fireEvent.click(screen.getByRole('button', { name: 'Filters_Clear' }));
  expect(onApply).toHaveBeenCalledWith({ du: '', statut: '' });
});

it('cache « Effacer les filtres » quand aucun filtre n’est actif', () => {
  render(<ListFilters filters={FILTERS} values={{ du: '', statut: '' }} onApply={() => {}} />);
  expect(screen.queryByRole('button', { name: 'Filters_Clear' })).not.toBeInTheDocument();
});
