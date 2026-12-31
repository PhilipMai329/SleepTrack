// Tests de la page et des filtres d'une liste.
import { describe, expect, it } from 'vitest';
import { apiListUrl, hasFilters, lastPage, listSearch, pageNumbers, pageRange, readFilters, readPage } from './listQuery.js';

const FILTERS = [
  { name: 'du', api: 'from', type: 'date', label: 'Filters_From' },
  { name: 'statut', api: 'status', type: 'select', label: 'Web_Status', options: [{ value: 'Paid' }, { value: 'Failed' }] },
  { name: 'titre', api: 'title', type: 'text', label: 'Filters_Title' }
];

describe('page et filtres dans l’adresse', () => {
  it('lit la page : un entier de 1 ou plus, sinon 1', () => {
    expect(readPage(new URLSearchParams('page=3'))).toBe(3);
    for (const bad of ['', 'page=0', 'page=-2', 'page=1.5', 'page=abc']) {
      expect(readPage(new URLSearchParams(bad))).toBe(1);
    }
  });

  it('ignore une date mal formée et une valeur inconnue d’une liste déroulante', () => {
    const values = readFilters(new URLSearchParams('du=2026-13&statut=Inconnu&titre=%20sommeil%20'), FILTERS);
    expect(values).toEqual({ du: '', statut: '', titre: 'sommeil' });
    expect(readFilters(new URLSearchParams('du=2026-01-05&statut=Paid'), FILTERS)).toEqual({ du: '2026-01-05', statut: 'Paid', titre: '' });
  });

  it('écrit l’adresse sans les filtres vides ni la page 1, en gardant les autres paramètres demandés', () => {
    expect(listSearch(1, { du: '', statut: 'Paid', titre: '' }, FILTERS).toString()).toBe('statut=Paid');
    expect(listSearch(2, { du: '2026-01-05', statut: '', titre: 'nuit' }, FILTERS).toString()).toBe('du=2026-01-05&titre=nuit&page=2');
    expect(listSearch(1, {}, FILTERS, { utilisateur: 'abc' }).toString()).toBe('utilisateur=abc');
  });

  it('traduit l’adresse en paramètres de l’API, 20 éléments par page', () => {
    expect(apiListUrl('/api/orders', 2, { statut: 'Paid', du: '', titre: '' }, FILTERS))
      .toBe('/api/orders?page=2&pageSize=20&status=Paid');
    expect(apiListUrl('/api/admin/reports', 1, { du: '2026-01-01' }, FILTERS, { userId: 'u1', vide: '' }))
      .toBe('/api/admin/reports?page=1&pageSize=20&from=2026-01-01&userId=u1');
  });

  it('sait si un filtre est actif', () => {
    expect(hasFilters({ du: '', statut: '' })).toBe(false);
    expect(hasFilters({ du: '', statut: 'Paid' })).toBe(true);
  });
});

describe('pagination', () => {
  it('calcule la dernière page (1 pour une liste vide)', () => {
    expect(lastPage(0)).toBe(1);
    expect(lastPage(20)).toBe(1);
    expect(lastPage(21)).toBe(2);
    expect(lastPage(137)).toBe(7);
  });

  it('calcule « X à Y sur Z »', () => {
    expect(pageRange(1, 20, 137, 20)).toEqual({ from: 1, to: 20 });
    expect(pageRange(7, 20, 137, 17)).toEqual({ from: 121, to: 137 });
    expect(pageRange(1, 20, 0, 0)).toEqual({ from: 0, to: 0 });
  });

  it('montre la première, la dernière et deux pages autour de la page actuelle', () => {
    expect(pageNumbers(1, 3)).toEqual([1, 2, 3]);
    expect(pageNumbers(6, 12)).toEqual([1, null, 4, 5, 6, 7, 8, null, 12]);
    expect(pageNumbers(1, 12)).toEqual([1, 2, 3, null, 12]);
    expect(pageNumbers(12, 12)).toEqual([1, null, 10, 11, 12]);
  });
});
