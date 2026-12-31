// Formulaire d'un équipement.
import { useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router';
import { apiFetch } from '../../../api/client.js';
import { useTexts } from '../../../i18n/TextsContext.jsx';
import LoadError from '../../../components/LoadError.jsx';
import { usePageData } from '../../../lib/usePageData.js';
import { BackLink, described, Field } from '../../entries/EntryFields.jsx';
import { EQUIPMENT_CATEGORIES, equipmentBody, equipmentForm, validateEquipment } from '../admin.js';
import { formErrors, FormErrorAlert, Loading, NotFound, Select } from '../AdminUi.jsx';
import { loadEquipment } from './AdminEquipmentDetailPage.jsx';

const FIELDS = ['name', 'category', 'displayOrder', 'description', 'affiliateUrl', 'imageUrl'];
const NO_ERRORS = { byField: {}, general: [] };

export default function AdminEquipmentFormPage() {
  const { t } = useTexts();
  const { id } = useParams();
  const page = usePageData(() => (id ? loadEquipment(id) : Promise.resolve(null)));
  const back = <BackLink to={id ? `/admin/materiel/${id}` : '/admin/materiel'}>{t(id ? 'AdminEquipment_BackToItem' : 'AdminEquipment_Back')}</BackLink>;

  if (page.error) return <div className="ap-main ap-narrow">{back}<LoadError onRetry={page.reload} /></div>;
  if (page.loading) return <Loading className="ap-main ap-narrow">{back}</Loading>;
  if (id && !page.data) return <NotFound back={back} />;
  return <EquipmentForm key={id ?? 'new'} item={page.data} back={back} />;
}

function EquipmentForm({ item, back }) {
  const { t } = useTexts();
  const navigate = useNavigate();
  const [form, setForm] = useState(() => equipmentForm(item));
  const [errors, setErrors] = useState(NO_ERRORS);
  const [busy, setBusy] = useState(false);
  const err = errors.byField;

  const set = (name) => (event) => {
    setForm({ ...form, [name]: event.target.value });
    if (err[name]) setErrors({ ...errors, byField: { ...err, [name]: undefined } });
  };

  async function submit(event) {
    event.preventDefault();
    const clientErrors = validateEquipment(form);
    if (Object.keys(clientErrors).length > 0) {
      setErrors(formErrors(clientErrors, null, FIELDS, t));
      return;
    }
    setBusy(true);
    try {
      const body = equipmentBody(form);
      if (item) {
        await apiFetch(`/api/equipment/${item.id}`, { method: 'PUT', body });
        navigate(`/admin/materiel/${item.id}`, { state: { notice: t('AdminEquipment_Saved', body.name) } });
      } else {
        await apiFetch('/api/equipment', { method: 'POST', body });
        navigate('/admin/materiel', { state: { notice: t('AdminEquipment_Added', body.name) } });
      }
    } catch (failure) {
      setErrors(formErrors({}, failure, FIELDS, t));
      setBusy(false);
    }
  }

  return (
    <div className="ap-main ap-narrow">
      {back}
      <h1 className="ap-h1 ad-title">{t(item ? 'AdminEquipment_EditTitle' : 'AdminEquipment_Add')}</h1>
      <FormErrorAlert title={t('AdminEquipment_NotSaved')} errors={errors} />

      <form className="ap-form ap-card ad-form" noValidate onSubmit={submit}>
        <Field id="ef-name" label={t('AdminEquipment_Field_Name')} hint={t('AdminEquipment_Field_NameHelp')} error={err.name}>
          <input {...described('ef-name', err.name, true)} className="ap-input" value={form.name} maxLength={200} onChange={set('name')} />
        </Field>
        <div className="ap-grid2 ad-grid">
          <Field id="ef-cat" label={t('AdminEquipment_Field_Category')} error={err.category}>
            <Select id="ef-cat" value={form.category} onChange={set('category')} error={err.category}>
              {EQUIPMENT_CATEGORIES.map((category) => <option key={category} value={category}>{t(`EquipmentCategory_${category}`)}</option>)}
            </Select>
          </Field>
          <Field id="ef-order" label={t('AdminEquipment_Field_Order')} hint={t('AdminEquipment_Field_OrderHelp')} error={err.displayOrder}>
            <input {...described('ef-order', err.displayOrder, true)} className="ap-input" type="number" inputMode="numeric" min="0" max="9999" step="1" value={form.displayOrder} onChange={set('displayOrder')} />
          </Field>
        </div>
        <Field id="ef-desc" label={t('AdminEquipment_Field_Description')} error={err.description}>
          <textarea {...described('ef-desc', err.description)} className="ap-input" rows={3} value={form.description} onChange={set('description')} />
        </Field>
        <Field id="ef-aff" label={t('AdminEquipment_Field_Affiliate')} hint={t('AdminEquipment_Field_AffiliateHelp')} error={err.affiliateUrl}>
          <input {...described('ef-aff', err.affiliateUrl, true)} className="ap-input" type="url" value={form.affiliateUrl} onChange={set('affiliateUrl')} />
        </Field>
        <Field id="ef-img" label={`${t('AdminEquipment_Field_Image')} ${t('Admin_Optional')}`} error={err.imageUrl}>
          <input {...described('ef-img', err.imageUrl)} className="ap-input" type="url" placeholder="https://" value={form.imageUrl} onChange={set('imageUrl')} />
        </Field>
        <div className="ap-row">
          <button type="submit" className="ap-btn ap-btn-main" disabled={busy}>
            {busy ? t('Admin_Saving') : t(item ? 'Admin_SaveChanges' : 'AdminEquipment_Create')}
          </button>
          <Link to={item ? `/admin/materiel/${item.id}` : '/admin/materiel'} className="ap-link">{t('Admin_Cancel')}</Link>
          {item && (
            <Link to={`/admin/materiel/${item.id}/supprimer`} className="ap-link ap-link-danger" style={{ marginLeft: 'auto' }}>{t('AdminEquipment_Delete')}</Link>
          )}
        </div>
      </form>
    </div>
  );
}
