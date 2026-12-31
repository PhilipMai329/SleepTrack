// Tests de la pagination.
import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, expect, it, vi } from 'vitest';
import Pagination from './Pagination.jsx';

vi.mock('../i18n/TextsContext.jsx', () => ({
  useTexts: () => ({ language: 'fr', t: (key, ...args) => [key, ...args].join('|') })
}));
afterEach(cleanup);

it('affiche « X à Y sur Z » et la page actuelle', () => {
  render(<Pagination page={2} pageSize={20} totalCount={45} shown={20} onChange={() => {}} />);
  expect(screen.getByRole('status')).toHaveTextContent('Pagination_Range|21|40|45');
  expect(screen.getByRole('button', { name: 'Pagination_Page|2' })).toHaveAttribute('aria-current', 'page');
  expect(screen.getByRole('button', { name: 'Pagination_Page|1' })).not.toHaveAttribute('aria-current');
});

it('désactive Précédent sur la première page et Suivant sur la dernière', () => {
  const { rerender } = render(<Pagination page={1} pageSize={20} totalCount={45} shown={20} onChange={() => {}} />);
  expect(screen.getByRole('button', { name: /Pagination_Previous/ })).toBeDisabled();
  expect(screen.getByRole('button', { name: /Pagination_Next/ })).toBeEnabled();
  rerender(<Pagination page={3} pageSize={20} totalCount={45} shown={5} onChange={() => {}} />);
  expect(screen.getByRole('button', { name: /Pagination_Next/ })).toBeDisabled();
});

it('demande la page voulue', () => {
  vi.spyOn(window, 'scrollTo').mockImplementation(() => {});
  const onChange = vi.fn();
  render(<Pagination page={2} pageSize={20} totalCount={100} shown={20} onChange={onChange} />);
  fireEvent.click(screen.getByRole('button', { name: /Pagination_Next/ }));
  fireEvent.click(screen.getByRole('button', { name: /Pagination_Previous/ }));
  fireEvent.click(screen.getByRole('button', { name: 'Pagination_Page|5' }));
  expect(onChange.mock.calls).toEqual([[3], [1], [5]]);
});

it('montre seulement le nombre d’éléments quand tout tient sur une page, et rien pour une liste vide', () => {
  const { rerender } = render(<Pagination page={1} pageSize={20} totalCount={3} shown={3} onChange={() => {}} />);
  expect(screen.getByRole('status')).toHaveTextContent('Pagination_Range|1|3|3');
  expect(screen.queryByRole('button')).not.toBeInTheDocument();
  rerender(<Pagination page={1} pageSize={20} totalCount={0} shown={0} onChange={() => {}} />);
  expect(screen.queryByRole('navigation')).not.toBeInTheDocument();
});
