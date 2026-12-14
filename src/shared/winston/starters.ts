/**
 * The question chips on a Winston page (docs/winston-context-plan.md, W4). The server builds up to three from the person's own situation; the page's fixed text fills what is
 * left. With nothing built, the fixed text stands exactly as before.
 */
export interface StarterChip {
  text: string
  /** Public id of the property the question is about (an exception's property). */
  propertyId?: string
  /** Why it is offered: the rule that raised it. Absent for a fixed starter. */
  reason?: string
}

export const MAX_STARTERS = 3

export function starterChips(fixed: readonly string[], built: readonly { text: string; propertyId?: string; rule: string }[] | undefined): StarterChip[] {
  const made: StarterChip[] = (built ?? []).slice(0, MAX_STARTERS).map((s) => ({ text: s.text, ...(s.propertyId ? { propertyId: s.propertyId } : {}), reason: s.rule }))
  if (made.length === 0) return fixed.map((text) => ({ text }))
  const out = [...made]
  for (const text of fixed) {
    if (out.length >= MAX_STARTERS) break
    if (!out.some((c) => c.text === text)) out.push({ text })
  }
  return out
}
