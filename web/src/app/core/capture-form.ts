/** Multipart body of a biometric capture: `images` plus text fields (login, pendingToken, position…). */
export function captureForm(
  images: readonly Blob[],
  fields: Record<string, string | null | undefined> = {},
  source = 'Camera',
): FormData {
  const form = new FormData();
  images.forEach((image, i) =>
    form.append('images', image, image instanceof File ? image.name : `capture-${i + 1}.jpg`),
  );
  form.append('source', source);
  for (const [name, value] of Object.entries(fields)) if (value) form.append(name, value);
  return form;
}
