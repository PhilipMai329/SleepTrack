// Tests des règles des articles.
import { describe, expect, it } from 'vitest';
import { groupEquipment, isPublished, paragraphs, splitTags } from './articles.js';

const now = new Date('2026-11-30T12:00:00Z');
const articles = [
  { id: 'a', type: 'Conseil', tags: 'écrans, routine', publishedAt: '2026-11-24T00:00:00Z' },
  { id: 'b', type: 'Actualite', tags: 'Routine', publishedAt: '2026-11-10T00:00:00Z' },
  { id: 'c', type: 'Blog', tags: 'sieste', publishedAt: '2026-12-15T00:00:00Z' },
  { id: 'd', type: 'Conseil', tags: '', publishedAt: '2026-11-28T00:00:00Z' }
];

describe('articles', () => {
  it('sépare les tags et ignore les vides', () => {
    expect(splitTags(' écrans , ,routine ')).toEqual(['écrans', 'routine']);
    expect(splitTags(null)).toEqual([]);
  });

  it('cache un article programmé', () => {
    expect(articles.filter((article) => isPublished(article, now)).map((article) => article.id)).toEqual(['a', 'b', 'd']);
  });

  it('coupe le texte en paragraphes sur les lignes vides', () => {
    expect(paragraphs('Un\r\n\r\nDeux\nsuite\n\n  \n')).toEqual(['Un', 'Deux\nsuite']);
  });
});

describe('équipement', () => {
  it('groupe par catégorie dans l’ordre de l’énumération, puis par ordre et par nom', () => {
    const groups = groupEquipment(
      [
        { name: 'Machine', category: 'Sonore', displayOrder: 1 },
        { name: 'Oreiller', category: 'Literie', displayOrder: 2 },
        { name: 'Couette', category: 'Literie', displayOrder: 2 },
        { name: 'Drap', category: 'Literie', displayOrder: 1 }
      ],
      'fr'
    );
    expect(groups.map((group) => group.category)).toEqual(['Literie', 'Sonore']);
    expect(groups[0].items.map((item) => item.name)).toEqual(['Drap', 'Couette', 'Oreiller']);
  });
});
