/** Marks a string for extraction without translating it now (it is translated where it is displayed). */
export function tk<T extends string>(text: T): T {
  return text;
}
