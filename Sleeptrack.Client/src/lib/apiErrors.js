// Messages d'erreur de l'API.
export function errorMessages(error) {
  const body = error?.body;
  if (body?.errors) {
    return Object.values(body.errors).flat();
  }
  return error?.title ? [error.title] : [];
}

export function fieldErrors(error) {
  const errors = error?.body?.errors ?? {};
  return Object.fromEntries(
    Object.entries(errors).map(([field, messages]) => [field.charAt(0).toLowerCase() + field.slice(1), messages[0]])
  );
}
