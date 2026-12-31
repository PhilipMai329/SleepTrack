// Règles des pages Articles et Équipement.
export const ARTICLE_TYPES = ['Blog', 'Actualite', 'Conseil', 'Autre'];
export const EQUIPMENT_CATEGORIES = ['Literie', 'Accessoires', 'Eclairage', 'Sonore', 'Technologie', 'Environnement'];

export function splitTags(tags) {
  return (tags ?? '')
    .split(',')
    .map((tag) => tag.trim())
    .filter(Boolean);
}

export function isPublished(article, now = new Date()) {
  return !article.publishedAt || new Date(article.publishedAt) <= now;
}

export function groupEquipment(items, language) {
  return EQUIPMENT_CATEGORIES.map((category) => ({
    category,
    items: items
      .filter((item) => item.category === category)
      .sort((a, b) => a.displayOrder - b.displayOrder || a.name.localeCompare(b.name, language))
  })).filter((group) => group.items.length > 0);
}

export function paragraphs(body) {
  return (body ?? '')
    .replace(/\r\n/g, '\n')
    .split(/\n\s*\n/)
    .map((paragraph) => paragraph.trim())
    .filter(Boolean);
}
