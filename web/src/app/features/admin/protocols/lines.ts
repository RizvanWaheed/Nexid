/** Splits a textarea into trimmed non-empty lines. */
export function lines(value: string): string[] {
  return value
    .split(/\r?\n/)
    .map(s => s.trim())
    .filter(Boolean);
}
