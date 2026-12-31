// Tests des règles de l'administration.
import { describe, expect, it } from 'vitest';
import {
  articleBody, articleForm, displayUrl, equipmentBody, equipmentForm, fromUtcInput, isAdmin, isScheduled,
  slugFromTitle, toUtcInput, validateArticle, validateEquipment
} from './admin.js';

describe('administration', () => {
  it('reconnaît le rôle administrateur', () => {
    expect(isAdmin({ role: 'Administrateur' })).toBe(true);
    expect(isAdmin({ role: 'Utilisateur' })).toBe(false);
    expect(isAdmin(null)).toBe(false);
  });

  it('raccourcit un lien pour la colonne Lien d’affiliation', () => {
    expect(displayUrl('https://www.boutique-exemple.ca/reveil-aube/')).toBe('boutique-exemple.ca/reveil-aube');
    expect(displayUrl('https://amazon.ca/dp/B0C1234567890123456789', 18)).toBe('amazon.ca/dp/B0C1…');
  });

  it('crée le lien d’un article comme l’API', () => {
    expect(slugFromTitle('Écrans le soir : 30 minutes qui changent la nuit')).toBe('ecrans-le-soir-30-minutes-qui-changent-la-nuit');
    expect(slugFromTitle(' !!! ')).toBe('article');
    expect(slugFromTitle('a'.repeat(250))).toHaveLength(180);
  });

  it('distingue un article programmé d’un article publié', () => {
    const now = new Date('2026-11-30T12:00:00Z');
    expect(isScheduled({ publishedAt: '2026-12-04T08:00:00Z' }, now)).toBe(true);
    expect(isScheduled({ publishedAt: '2026-11-24T13:00:00Z' }, now)).toBe(false);
  });

  it('garde la date de publication en UTC dans le champ datetime-local', () => {
    expect(toUtcInput('2026-11-24T13:00:00Z')).toBe('2026-11-24T13:00');
    expect(fromUtcInput('2026-11-24T13:00')).toBe('2026-11-24T13:00:00Z');
  });
});

describe('formulaire du matériel', () => {
  const valid = { ...equipmentForm(null), name: 'Réveil', description: 'Lumière', affiliateUrl: 'https://boutique-exemple.ca/reveil' };

  it('accepte un équipement complet et l’envoie au format de l’API', () => {
    expect(validateEquipment(valid)).toEqual({});
    expect(equipmentBody({ ...valid, displayOrder: '3', imageUrl: ' ' })).toMatchObject({ displayOrder: 3, imageUrl: null, category: 'Literie' });
  });

  it('signale les deux erreurs de la maquette : nom vide et lien sans https://', () => {
    expect(validateEquipment({ ...valid, name: ' ', affiliateUrl: 'boutique-exemple.ca/reveil' })).toEqual({
      name: 'Equipment_Name_Required',
      affiliateUrl: 'Equipment_AffiliateUrl_Url'
    });
  });

  it('borne l’ordre d’affichage de 0 à 9999', () => {
    expect(validateEquipment({ ...valid, displayOrder: '10000' }).displayOrder).toBe('Equipment_DisplayOrder_Range');
    expect(validateEquipment({ ...valid, displayOrder: '' }).displayOrder).toBe('Equipment_DisplayOrder_Range');
  });
});

describe('formulaire des articles', () => {
  const valid = { ...articleForm(null, new Date('2026-11-24T13:00:00Z')), title: 'Titre', type: 'Conseil', body: 'Texte' };

  it('accepte un article complet, sans lien envoyé', () => {
    expect(validateArticle(valid)).toEqual({});
    expect(articleBody(valid)).toEqual({
      title: 'Titre', type: 'Conseil', publishedAt: '2026-11-24T13:00:00Z', summary: null, body: 'Texte', tags: null, coverImageUrl: null
    });
  });

  it('demande un titre, un type et un contenu', () => {
    expect(validateArticle({ ...valid, title: '', type: '', body: ' ' })).toEqual({
      title: 'Article_Title_Required', type: 'AdminArticles_Type_Required', body: 'Article_Body_Required'
    });
  });

  it('reprend les tags d’un article existant avec des espaces', () => {
    expect(articleForm({ title: 'x', tags: 'écrans,routine', publishedAt: '2026-11-24T13:00:00Z' }).tags).toBe('écrans, routine');
  });
});
