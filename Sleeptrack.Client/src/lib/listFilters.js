// Filtres communs des listes.
export const DATE_RANGE = [
  { name: 'du', api: 'from', type: 'date', label: 'Filters_From' },
  { name: 'au', api: 'to', type: 'date', label: 'Filters_To' }
];

export const options = (values, labelOf) => values.map((value) => ({ value, label: labelOf(value) }));
