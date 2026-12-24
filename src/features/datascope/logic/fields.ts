/** Whether a field or figure answers to what was typed: its label, or a synonym where the catalogue sends one. */
export function matches(query: string, label: string, synonyms: readonly string[] = []): boolean {
  const q = query.trim().toLowerCase()
  return !q || [label, ...synonyms].some((text) => text.toLowerCase().includes(q))
}
