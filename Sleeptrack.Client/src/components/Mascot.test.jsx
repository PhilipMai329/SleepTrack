// Tests de la mascotte.
import { render } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import Mascot from './Mascot.jsx';

vi.mock('../i18n/TextsContext.jsx', () => ({
  useTexts: () => ({ t: (key, ...args) => [key, ...args].join('|') })
}));

const draw = (id) => render(<Mascot mascot={{ id, key: id, label: id, message: '' }} />).container.querySelector('svg');

describe('Mascot', () => {
  it('dessine les 6 états de la maquette, chacun différemment', () => {
    const states = ['radieuse', 'forme', 'correcte', 'fatiguee', 'epuisee', 'accueil'];
    const drawings = states.map((id) => draw(id).innerHTML);
    expect(new Set(drawings).size).toBe(6);
  });

  it('ajoute les Zzz seulement quand la mascotte est épuisée', () => {
    expect(draw('epuisee').querySelectorAll('text')).toHaveLength(2);
    expect(draw('forme').querySelectorAll('text')).toHaveLength(0);
  });

  it('décrit la mascotte aux lecteurs d’écran avec le libellé traduit', () => {
    const svg = draw('fatiguee');
    expect(svg).toHaveAttribute('role', 'img');
    expect(svg.getAttribute('aria-label')).toBe('Mascot_AriaLabel|fatiguee|Mascot_fatiguee_Description');
  });

  it("utilise l'état d'accueil pour un état inconnu", () => {
    expect(draw('inconnu').innerHTML).toBe(draw('accueil').innerHTML);
  });
});
