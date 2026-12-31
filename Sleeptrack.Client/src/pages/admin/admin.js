// Règles des écrans d'administration.
export const ADMIN_ROLE = 'Administrateur';
export const ROLES = ['Utilisateur', 'Administrateur'];
export const EQUIPMENT_CATEGORIES = ['Literie', 'Accessoires', 'Eclairage', 'Sonore', 'Technologie', 'Environnement'];
export const ARTICLE_TYPES = ['Blog', 'Actualite', 'Conseil', 'Autre'];

export const isAdmin = (user) => user?.role === ADMIN_ROLE;

export function displayUrl(url, max = 32) {
  const text = (url ?? '').replace(/^https?:\/\//i, '').replace(/^www\./i, '').replace(/\/$/, '');
  return text.length > max ? `${text.slice(0, max - 1)}…` : text;
}

export function isWebUrl(value) {
  try {
    const url = new URL(value);
    return (url.protocol === 'https:' || url.protocol === 'http:') && url.hostname.includes('.');
  } catch {
    return false;
  }
}

export function slugFromTitle(title) {
  const root = title
    .normalize('NFD')
    .replace(/[̀-ͯ]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-+|-+$/g, '');
  const slug = root || 'article';
  return slug.length > 180 ? slug.slice(0, 180).replace(/-+$/, '') : slug;
}

export const isScheduled = (article, now = new Date()) => article.publishedAt != null && new Date(article.publishedAt) > now;

export const toUtcInput = (iso) => (iso ? new Date(iso).toISOString().slice(0, 16) : '');
export const fromUtcInput = (value) => (value ? `${value}:00Z` : null);

export function equipmentForm(item) {
  return {
    name: item?.name ?? '',
    category: item?.category ?? EQUIPMENT_CATEGORIES[0],
    displayOrder: String(item?.displayOrder ?? 0),
    description: item?.description ?? '',
    affiliateUrl: item?.affiliateUrl ?? '',
    imageUrl: item?.imageUrl ?? ''
  };
}

export function equipmentBody(form) {
  return {
    name: form.name.trim(),
    category: form.category,
    displayOrder: Number(form.displayOrder),
    description: form.description.trim(),
    affiliateUrl: form.affiliateUrl.trim(),
    imageUrl: form.imageUrl.trim() || null
  };
}

export function validateEquipment(form) {
  const errors = {};
  if (!form.name.trim()) errors.name = 'Equipment_Name_Required';
  else if (form.name.trim().length > 200) errors.name = 'Equipment_Name_MaxLength';
  const order = Number(form.displayOrder);
  if (form.displayOrder === '' || !Number.isInteger(order) || order < 0 || order > 9999) errors.displayOrder = 'Equipment_DisplayOrder_Range';
  if (!form.description.trim()) errors.description = 'Equipment_Description_Required';
  if (!form.affiliateUrl.trim()) errors.affiliateUrl = 'Equipment_AffiliateUrl_Required';
  else if (!isWebUrl(form.affiliateUrl.trim())) errors.affiliateUrl = 'Equipment_AffiliateUrl_Url';
  else if (form.affiliateUrl.trim().length > 1000) errors.affiliateUrl = 'Equipment_AffiliateUrl_MaxLength';
  if (form.imageUrl.trim() && !isWebUrl(form.imageUrl.trim())) errors.imageUrl = 'Admin_Url_Invalid';
  return errors;
}

export function articleForm(article, now = new Date()) {
  return {
    title: article?.title ?? '',
    type: article?.type ?? '',
    publishedAt: toUtcInput(article?.publishedAt ?? now.toISOString()),
    summary: article?.summary ?? '',
    body: article?.body ?? '',
    tags: article?.tags ? article.tags.split(',').join(', ') : '',
    coverImageUrl: article?.coverImageUrl ?? ''
  };
}

export function articleBody(form) {
  return {
    title: form.title.trim(),
    type: form.type,
    publishedAt: fromUtcInput(form.publishedAt),
    summary: form.summary.trim() || null,
    body: form.body.trim(),
    tags: form.tags.trim() || null,
    coverImageUrl: form.coverImageUrl.trim() || null
  };
}

export function validateArticle(form) {
  const errors = {};
  if (!form.title.trim()) errors.title = 'Article_Title_Required';
  else if (form.title.trim().length > 200) errors.title = 'Article_Title_MaxLength';
  if (!ARTICLE_TYPES.includes(form.type)) errors.type = 'AdminArticles_Type_Required';
  if (!form.publishedAt) errors.publishedAt = 'AdminArticles_Date_Required';
  if (form.summary.trim().length > 500) errors.summary = 'Article_Summary_MaxLength';
  if (!form.body.trim()) errors.body = 'Article_Body_Required';
  else if (form.body.trim().length > 4000) errors.body = 'Article_Body_MaxLength';
  if (form.tags.length > 300) errors.tags = 'Article_Tags_MaxLength';
  if (form.coverImageUrl.trim() && !isWebUrl(form.coverImageUrl.trim())) errors.coverImageUrl = 'Admin_Url_Invalid';
  return errors;
}
